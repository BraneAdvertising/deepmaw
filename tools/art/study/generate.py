"""Run offline image-to-mesh or mesh refinement with a local MLX pipeline package."""
import argparse
import importlib
import json
from pathlib import Path
from time import monotonic

import mlx.core as mx
import numpy as np
from PIL import Image
import trimesh


def export(mesh, folder, details):
    if not len(mesh.faces) or not np.isfinite(mesh.vertices).all():
        raise ValueError("Empty or nonfinite output")
    folder.mkdir(exist_ok=True, parents=True)
    with (folder / "model.glb").open("xb") as stream:
        stream.write(mesh.export(file_type="glb", include_normals=False))
    details.update(vertices=len(mesh.vertices), triangles=len(mesh.faces), bounds=mesh.bounds.tolist(),
                   peak_mlx_bytes=mx.get_peak_memory())
    (folder / "run.json").write_text(json.dumps(details, indent=2, default=str))
    print(folder, details, flush=True)


def run(args):
    start = monotonic()
    module = importlib.import_module(args.package + ".pipeline_mlx")
    index = json.loads((args.weights / "config.json").read_text())
    pipeline = getattr(module, index["pipeline"])
    image = Image.open(args.image)
    if image.mode != "RGBA":
        raise ValueError("Use a transparent RGBA reference")
    if not args.coarse:
        pipe = pipeline.from_pretrained(args.weights, low_ram=True, local_files_only=True)
        pipe.vision["model"] = str(args.encoder.resolve())
        options = dict(seed=args.seed, num_latents=4096, num_inference_steps=args.steps or 50,
                       guidance_scale=5, target_faces=None)
        result = pipe(image, **options)
        mesh = trimesh.Trimesh(result.vertices, result.faces, process=False)
        export(mesh, args.output, dict(vars(args), sampling=options, seconds=monotonic()-start))
        return

    from guidance import sample, prepare_views
    model = pipeline(args.weights, image_encoder=str(args.encoder.resolve()), stages=tuple(args.stages),
                     torch_dtype=None, revision=None, local_files_only=True, low_ram=args.stream)
    print("Stages and defaults", model.sampling_defaults, "dtype", model.dtype)
    generator = module.Generator().manual_seed(args.seed)
    if args.resume:
        generator.key = mx.array(json.loads(args.resume.read_text())["next_key"], dtype=mx.uint32)
    mesh = module.load_coarse(args.coarse)
    references = prepare_views(image, args.aux)
    for res in args.stages:
        stage_start = monotonic()
        folder = args.output if len(args.stages) == 1 else args.output / str(res)
        config, network = model._denoisers.pop(res)
        settings = config["sampling"].copy()
        if args.steps:
            settings["steps"] = args.steps
        patch = config["denoiser"]["patch_size"]
        mx.set_cache_limit(2 * 1024**3)
        voxel = importlib.import_module(args.package + ".utils.voxelization_mlx")
        extract = importlib.import_module(args.package + ".utils.sparse_mc_mlx")
        coords = voxel.mesh_patches(mx.array(mesh.vertices.astype(np.float32)),
                                    mx.array(mesh.faces.astype(np.int32)), res, patch, args.tokens)
        print(f"{res} at {len(coords)} active patches", flush=True)
        contexts = {key: model._encoder(module.prepare_image(im), config["image_size"])
                    for key, im in references.items()}
        mx.eval(list(contexts.values()))
        if res == args.stages[-1]:
            del model
        mx.clear_cache()
        if args.aux or args.detail:
            sdf = sample(network, coords, contexts, generator, patch, settings, res, args.detail)
        else:
            sdf = module.sample_x0(network, mx.array(coords.astype(np.int32)), contexts["main"], generator,
                                   patch_size=patch, resolution=res, **settings)
        samples = np.asarray(sdf.astype(mx.float32))
        if not np.isfinite(samples).all():
            raise ArithmeticError("Nonfinite field")
        del sdf, contexts, network
        mx.clear_cache()
        folder.mkdir(exist_ok=True, parents=True)
        with (folder / "field.npz").open("xb") as stream:
            np.savez_compressed(stream, sdf=samples, indices=coords[:, 1:], res=res, patch=patch,
                                threshold=config["mc_threshold"])
        v, f = extract.sparse_mc_infer(samples, coords[:, 1:], res, patch, mc_threshold=config["mc_threshold"])
        mesh = module.export_mesh(v, f, None)
        export(mesh, folder, dict(vars(args), sampling=settings, views=list(references), stage=res,
                                  tokens_used=len(coords), seconds=monotonic()-stage_start,
                                  next_key=generator.key.tolist()))
        del samples, v, f


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("package")
    for key in ["image", "weights", "encoder", "output"]:
        cli.add_argument(key, type=Path)
    cli.add_argument("--seed", type=int, default=2026)
    cli.add_argument("--steps", type=int)
    cli.add_argument("--coarse", type=Path)
    cli.add_argument("--stages", type=int, nargs="+", choices=[512, 1024, 1536], default=[512, 1024])
    cli.add_argument("--tokens", type=int, default=180000)
    cli.add_argument("--aux", type=Path, help="Folder of optional extra view PNGs")
    cli.add_argument("--detail", type=float, help="High-frequency guidance")
    cli.add_argument("--stream", action="store_true", help="Stream refinement blocks from disk")
    cli.add_argument("--resume", type=Path, help="Previous run.json with the cascade RNG state")
    options = cli.parse_args()
    if options.output.exists():
        cli.error("Choose an unused output folder")
    if options.steps is not None and options.steps < 1 or options.tokens < 1:
        cli.error("Steps and tokens must be positive")
    if options.stages != sorted(set(options.stages)):
        cli.error("Select each stage once in ascending order")
    run(options)
