// Run only in a disposable project with the target editor and render pipeline.
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class HatchlingImport
{
    static string Folder;

    static Texture2D Map(string name, bool normal=false)
    {
        string p = Folder + name + ".png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(p);
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    public static void Build() => Import("Hatchling");
    public static void BuildJuvenile() => Import("Juvenile");

    static void Import(string stage)
    {
        Folder = "Assets/Abyssal" + stage + "/";
        string Model = Folder + stage + ".fbx";
        var importer = (ModelImporter) AssetImporter.GetAtPath(Model);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importCameras = importer.importLights = false;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        var takes = importer.defaultClipAnimations;
        foreach (var c in takes)
        {
            Debug.Log("TAKE " + c.name + " " + c.firstFrame + " " + c.lastFrame);
            c.name = c.name.Split('|').Last();
            c.loopTime = new[]{"Idle","Walk","Run","Swim"}.Contains(c.name);
            c.keepOriginalPositionY = c.keepOriginalPositionXZ = c.keepOriginalOrientation = true;
        }
        importer.clipAnimations = takes;
        importer.SaveAndReimport();
        var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
            .Where(c=>!c.name.StartsWith("__")).ToDictionary(c=>c.name);
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        var skin = obj.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
        var transforms = obj.GetComponentsInChildren<Transform>().ToDictionary(t=>t.name);
        foreach(var id in new[]{"hips","jaw","head","anchor_mouth","anchor_chest","tail_9","foot_L","hand_R"})
            if(!transforms.ContainsKey(id)) throw new Exception("Missing " + id);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if(!shader) throw new Exception("URP Lit unavailable");
        var materials = skin.sharedMaterials;
        for(int i=0;i<materials.Length;i++)
        {
            var src = materials[i];
            Debug.Log("SURFACE " + src.name + " " + src.color);
            var m = new Material(shader);
            m.name = src.name;
            m.SetColor("_BaseColor",src.color);
            m.SetFloat("_Smoothness",.46f);
            if(m.name == "Slate")
            {
                m.SetColor("_BaseColor",Color.white);
                m.SetTexture("_BaseMap", Map("Albedo"));
                m.SetTexture("_BumpMap",Map("Normal",true));
                m.SetFloat("_BumpScale",.82f);
                m.EnableKeyword("_NORMALMAP");
            }
            if(m.name == "Iris")
            {
                var tex = Map("Iris");
                m.SetColor("_BaseColor",Color.white);
                m.SetTexture("_BaseMap",tex);
                m.SetFloat("_Smoothness",.82f);
                m.SetTexture("_EmissionMap",tex);
                m.SetColor("_EmissionColor",Color.white*.475f);
                m.EnableKeyword("_EMISSION");
            }
            if(m.name == "Luminous")
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(.005f,.77f,.94f));
            }
            AssetDatabase.CreateAsset(m, Folder + m.name + ".mat");
            materials[i]=m;
        }
        skin.sharedMaterials=materials;
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder+stage+".controller");
        if(!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(Folder+stage+".controller");
        if(controller.layers.Length==0) controller.AddLayer("Base Layer");
        var machine = controller.layers[0].stateMachine;
        foreach(var state in machine.states) machine.RemoveState(state.state);
        var mesh = new Mesh();
        var extents = new Bounds();
        foreach(var name in new[]{"Idle","Walk","Run","Bite","Swim","Roar","AtomicBreath"})
        {
            var clip = clips[name];
            if(name=="Run" && (!clip.isLooping || Mathf.Abs(clip.length-1.2f)>.001f))
                throw new Exception("Expected two looping 18-frame bounds at 30 fps");
            var state=controller.AddMotion(clip);
            if(name=="Idle") machine.defaultState=state;
            var jaw = transforms["jaw"];
            var foot = transforms["hand_L"];
            var tip = transforms["tail_9"];
            var samples = new HashSet<Vector3>();
            for(int i=0;i<=30;i++)
            {
                clip.SampleAnimation(obj, clip.length*i/30);
                skin.BakeMesh(mesh);
                mesh.RecalculateBounds();
                extents.Encapsulate(mesh.bounds);
                if(!(mesh.bounds.size.magnitude>.1f && mesh.bounds.size.magnitude<12))
                    throw new Exception("Invalid bounds " + mesh.bounds);
                samples.Add(name=="Walk" || name=="Run" ? foot.position : name=="Swim" ? tip.position : jaw.position);
            }
            Debug.Log("SAMPLE " + name + " " + clip.length + " " + mesh.bounds + " poses " + samples.Count);
            if(samples.Count<5) throw new Exception("Missing motion " + name);
        }
        skin.localBounds=extents;
        clips["Idle"].SampleAnimation(obj,0);
        var animator = obj.GetComponent<Animator>();
        if(!animator) animator = obj.AddComponent<Animator>();
        animator.runtimeAnimatorController=controller;
        PrefabUtility.SaveAsPrefabAsset(obj,Folder+stage+".prefab");
        AssetDatabase.SaveAssets();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder+stage+".prefab");
        var saved = prefab.GetComponent<Animator>();
        var renderer = prefab.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
        if(!saved || !saved.runtimeAnimatorController || saved.runtimeAnimatorController.animationClips.Length != 7
            || machine.defaultState.name != "Idle" || renderer.bones.Length!=30
            || renderer.sharedMaterials.Length!=8 || renderer.sharedMaterials.Any(m=>!m || m.shader!=shader)
            || renderer.sharedMaterials.Single(m=>m.name=="Iris").GetTexture("_BaseMap")==null
            || renderer.sharedMaterials.Single(m=>m.name=="Slate").GetTexture("_BumpMap")==null)
            throw new Exception("Incomplete prefab");
        // A reused project can contain spare material copies alongside the prefab.
        var assets = AssetDatabase.GetDependencies(Folder+stage+".prefab",true)
            .Where(path=>path.StartsWith(Folder,StringComparison.Ordinal)).ToArray();
        if(assets.Length!=14) throw new Exception("Unexpected prefab files: " + string.Join(", ",assets));
        UnityEditor.AssetPackage.Package.Export(new UnityEditor.AssetPackage.ExportPackageParameters(
            assets,stage+".unitypackage",ownerOrgId:"",flags:ExportPackageOptions.Default));
        Debug.Log("PASS Unity import, " + clips.Count + " clips, " + skin.bones.Length +
            " bones, " + skin.sharedMesh.triangles.Length/3 + " triangles, " + materials.Length + " materials");
    }
}
