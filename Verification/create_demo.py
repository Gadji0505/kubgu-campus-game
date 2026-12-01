"""Encode actual Unity screen captures as a portable MJPEG AVI and a small GIF.
No third-party video encoder; Pillow is used for JPEG encoding only. No audio track.
Usage: python create_demo.py FRAME_DIRECTORY OUTPUT_DIRECTORY
"""
from pathlib import Path
import io
import struct
import sys
from PIL import Image


def chunk(tag, data):
    return tag + struct.pack('<I', len(data)) + data + (b'\0' if len(data) % 2 else b'')


def make_demo(source, output):
    source, output = Path(source), Path(output)
    output.mkdir(parents=True, exist_ok=True)
    frames = sorted(source.glob('frame-*.png'))
    if not frames:
        raise RuntimeError('No rendered frames')
    width, height, fps = 800, 500, 8
    jpegs, preview = [], []
    for i, filename in enumerate(frames):
        with Image.open(filename) as image:
            image = image.convert('RGB').resize((width, height), Image.Resampling.LANCZOS)
            buffer = io.BytesIO()
            image.save(buffer, 'JPEG', quality=82)
            jpegs.append(buffer.getvalue())
            if i % 2 == 0:
                preview.append(image.resize((560, 350)).quantize(colors=128))
    maximum = max(map(len, jpegs))
    avih = struct.pack('<14I', 1_000_000 // fps, maximum * fps, 0, 0x10,
                       len(jpegs), 0, 1, maximum, width, height, 0, 0, 0, 0)
    strh = struct.pack('<4s4sIHHIIIIIIIIhhhh', b'vids', b'MJPG', 0, 0, 0,
                       0, 1, fps, 0, len(jpegs), maximum, 0xffffffff, 0,
                       0, 0, width, height)
    strf = struct.pack('<IiiHH4sIiiII', 40, width, height, 1, 24, b'MJPG',
                       width * height * 3, 0, 0, 0, 0)
    hdrl = chunk(b'LIST', b'hdrl' + chunk(b'avih', avih) +
                 chunk(b'LIST', b'strl' + chunk(b'strh', strh) + chunk(b'strf', strf)))
    movi = bytearray(b'movi')
    index = bytearray()
    for jpeg in jpegs:
        offset = len(movi)
        movi.extend(chunk(b'00dc', jpeg))
        index.extend(struct.pack('<4sIII', b'00dc', 0x10, offset, len(jpeg)))
    body = b'AVI ' + hdrl + chunk(b'LIST', bytes(movi)) + chunk(b'idx1', bytes(index))
    (output / 'KubGU-demo.avi').write_bytes(b'RIFF' + struct.pack('<I', len(body)) + body)
    preview[0].save(output / 'KubGU-preview.gif', save_all=True, append_images=preview[1:],
                    duration=250, loop=0, optimize=False)
    # Keep full-resolution stills from the actual render for documentation.
    for name, idx in [('01-gameplay.png', min(16, len(frames)-1)),
                      ('02-middle.png', len(frames)//2),
                      ('03-final-floor.png', max(0, len(frames)-25))]:
        (output / name).write_bytes(frames[idx].read_bytes())
    if (source / 'result.png').exists():
        (output / '04-result.png').write_bytes((source / 'result.png').read_bytes())
    print(f'Encoded {len(jpegs)} actual Unity captures, {len(jpegs)/fps:.2f} sec, AVI + GIF')


if __name__ == '__main__':
    make_demo(sys.argv[1], sys.argv[2])
