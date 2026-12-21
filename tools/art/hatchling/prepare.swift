// Segment the two full-frame studio references for mesh conditioning.
import Vision
import CoreImage
import Foundation

let context = CIContext(options: [.cacheIntermediates: false])
for arg in CommandLine.arguments.dropFirst() {
    let src = URL(fileURLWithPath: arg)
    let request = VNGenerateForegroundInstanceMaskRequest()
    let handler = VNImageRequestHandler(url: src)
    try handler.perform([request])
    guard let mask = request.results?.first else { fatalError("No foreground in \(src)") }
    print(src.lastPathComponent, mask.allInstances)
    let pixelBuffer = try mask.generateMaskedImage(ofInstances: mask.allInstances, from: handler, croppedToInstancesExtent: false)
    let dest = src.deletingLastPathComponent().deletingLastPathComponent().appendingPathComponent(src.lastPathComponent)
    try context.writePNGRepresentation(of: CIImage(cvPixelBuffer: pixelBuffer), to: dest, format: .RGBA8, colorSpace: CGColorSpace(name: CGColorSpace.sRGB)!)
}
