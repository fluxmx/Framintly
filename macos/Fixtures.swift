import Foundation
import CoreGraphics
import ImageIO

// Deterministic landscapes with EXIF and inert companion files for desktop tests.
for i in 0...2 {
    let folder = URL(fileURLWithPath: CommandLine.arguments[1])
    let stem = ["01-Dawn", "02-Valley", "03-Dusk"][i]
    let space = CGColorSpaceCreateDeviceRGB()
    let width = 1912, height = 1200
    let c = CGContext(data: nil, width: width, height: height, bitsPerComponent: 8,
                      bytesPerRow: 0, space: space, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
    let sky:[CGFloat] = [0.99,0.64,0.42,1, 0.98,0.84,0.68,1, 0.15,0.39,0.55,1]
    let gradient = CGGradient(colorSpace: space, colorComponents: sky, locations: nil, count: 3)!
    c.drawLinearGradient(gradient, start: .zero, end: CGPoint(x: 0, y: height), options: [])
    c.setFillColor(red: 1, green: 0.96, blue: 0.79, alpha: 1)
    c.fillEllipse(in: CGRect(x: 1150-i*335, y: 710-i*65, width: 154, height: 154))
    for layer in 0...5 {
        let d = CGFloat(layer)
        c.setFillColor(red: 0.47-d*0.08, green: 0.54-d*0.078, blue: 0.62-d*0.08, alpha: 1)
        c.move(to: .zero)
        for x in 0...width {
            let f = Double(x)*0.004 + Double(layer*5+i*3)
            let ridge = 115*sin(f)+55*sin(f*2.4)+19*sin(f*5.9)
            let detail = 7*cos(f*20)+3*sin(f*54)+2*cos(f*109)
            c.addLine(to: CGPoint(x: Double(x), y: Double(640-layer*99)+ridge+detail))
        }
        c.addLine(to: CGPoint(x: width, y: 0))
        c.closePath()
        c.fillPath()
    }
    var exif: [CFString:Any] = [kCGImagePropertyExifDateTimeOriginal: "2023:09:\(17+i) 10:05:24",
        kCGImagePropertyExifExposureTime: 0.0125, kCGImagePropertyExifFNumber: 5.6,
        kCGImagePropertyExifFocalLength: 600, kCGImagePropertyExifISOSpeedRatings: [i == 0 ? 200 : 100]]
    if i != 1 { exif[kCGImagePropertyExifLensModel] = "150-600mm F5-6.3" }
    let meta: [CFString:Any] = [kCGImagePropertyExifDictionary: exif,
        kCGImagePropertyTIFFDictionary: [kCGImagePropertyTIFFModel:"Test Camera"]]
    let jpg = folder.appendingPathComponent(stem+".jpg")
    let dest = CGImageDestinationCreateWithURL(jpg as CFURL, "public.jpeg" as CFString, 1, nil)!
    CGImageDestinationAddImage(dest, c.makeImage()!, meta as CFDictionary)
    precondition(CGImageDestinationFinalize(dest))
    try Data("Synthetic test only".utf8).write(to: folder.appendingPathComponent(stem+".ARW"))
}
