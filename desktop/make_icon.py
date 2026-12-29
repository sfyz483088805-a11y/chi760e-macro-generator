import pathlib
from PIL import Image, ImageDraw, ImageFilter

OUT_PATH = pathlib.Path(__file__).resolve().parent / "chi760e_app.ico"
OUT_PATH.parent.mkdir(parents=True, exist_ok=True)

SIZE = 512
# Diagonal gradient background (#0d7a6f -> #1a7a8a)
base = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
grad = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
px = grad.load()
c1 = (13, 122, 111)
c2 = (22, 112, 146)
for y in range(SIZE):
    for x in range(SIZE):
        t = (x * 0.55 + y * 0.45) / SIZE
        if t < 0.0:
            t = 0.0
        if t > 1.0:
            t = 1.0
        r = int(c1[0] + (c2[0] - c1[0]) * t)
        g = int(c1[1] + (c2[1] - c1[1]) * t)
        b = int(c1[2] + (c2[2] - c1[2]) * t)
        px[x, y] = (r, g, b, 255)

# Rounded square mask
pad = 24
mask = Image.new("L", (SIZE, SIZE), 0)
md = ImageDraw.Draw(mask)
md.rounded_rectangle([pad, pad, SIZE - pad, SIZE - pad], radius=104, fill=255)
base.paste(grad, (0, 0), mask)

# Subtle top specular sheen
sheen = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
sd = ImageDraw.Draw(sheen)
sd.ellipse([-60, -140, SIZE + 60, 250], fill=(255, 255, 255, 34))
sheen_clipped = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
sheen_clipped.paste(sheen, (0, 0), mask)
base = Image.alpha_composite(base, sheen_clipped)

# Subtle oscilloscope grid lines inside rounded square
grid_layer = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
gd = ImageDraw.Draw(grid_layer)
for i in range(1, 5):
    pos = pad + (SIZE - 2 * pad) * i / 5.0
    gd.line([(pad + 20, pos), (SIZE - pad - 20, pos)], fill=(255, 255, 255, 24), width=2)
    gd.line([(pos, pad + 20), (pos, SIZE - pad - 20)], fill=(255, 255, 255, 24), width=2)
grid_clipped = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
grid_clipped.paste(grid_layer, (0, 0), mask)
base = Image.alpha_composite(base, grid_clipped)

# Crisp inner border
bd = ImageDraw.Draw(base)
bd.rounded_rectangle([pad + 3, pad + 3, SIZE - pad - 3, SIZE - pad - 3], radius=101, outline=(255, 255, 255, 58), width=4)


# Electrochemistry oscilloscope trace (CV/pulse waveform matching SVG brand mark)
def pt(vx, vy):
    margin = 76
    span = SIZE - 2 * margin
    return (margin + (vx / 24.0) * span, margin + (vy / 24.0) * span)


wave_pts = [
    pt(1.2, 14.0),
    pt(4.5, 14.0),
    pt(7.6, 5.2),
    pt(11.6, 18.4),
    pt(15.2, 4.6),
    pt(17.9, 14.0),
    pt(22.8, 14.0),
]

# Soft phosphor glow behind trace
glow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
gld = ImageDraw.Draw(glow)
gld.line(wave_pts, fill=(130, 255, 238, 180), width=42, joint="curve")
glow = glow.filter(ImageFilter.GaussianBlur(radius=14))
base = Image.alpha_composite(base, glow)

# Sharp white trace with rounded end caps
td = ImageDraw.Draw(base)
td.line(wave_pts, fill=(255, 255, 255, 255), width=28, joint="curve")
for (x, y) in wave_pts:
    r = 14
    td.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, 255))

# Subtle amber OCP marker dot on crest
ox, oy = pt(15.2, 4.6)
td.ellipse([ox - 19, oy - 19, ox + 19, oy + 19], fill=(251, 191, 36, 255), outline=(255, 255, 255, 255), width=5)

sizes = [(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
base.save(OUT_PATH, format="ICO", sizes=sizes)
print(f"ICON_OK: {OUT_PATH} ({OUT_PATH.stat().st_size} bytes)")
