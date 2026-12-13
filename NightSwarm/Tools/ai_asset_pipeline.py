"""
Night Swarm - AI Asset Pipeline (kurasi & retouch otomatis)
============================================================
Input : gambar mentah 1024 px dari Figma AI (gpt-image-2.5-flare) di folder ai_raw/
Output: sprite pixel-art kecil (PNG transparan) di Assets/Resources/Art/ + preview di Tools/preview/

Langkah per gambar:
  1. Chroma key: background magenta #FF00FF -> transparan (+ buang "fringe" magenta di tepi).
  2. Untuk sprite sheet: cari objek terpisah (connected components) lalu potong satu per satu.
  3. Crop ke bounding box, downscale ke tinggi target (filter BOX, alpha di-threshold supaya tepi tajam).
  4. Tile tanah dibuat seamless manual (offset 50% + blend silang), karena hasil AI tidak benar-benar seamless.

Jalankan:  python3 Tools/ai_asset_pipeline.py <folder ai_raw>
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parent.parent          # folder project Unity
OUT = ROOT / "Assets" / "Resources" / "Art"
PREVIEW = ROOT / "Tools" / "preview"


def chroma_key(img: Image.Image) -> np.ndarray:
    """RGB -> RGBA float, magenta jadi alpha 0."""
    a = np.asarray(img.convert("RGB")).astype(np.float32) / 255.0
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    # "magentaness": merah & biru tinggi, hijau rendah
    mag = np.clip(np.minimum(r, b) - g, 0, 1)
    # Versi 1 (gagal): semua piksel "magenta-ish" dihapus -> jamur ungu ikut hilang.
    # Versi 2: background = area magenta yang TERHUBUNG ke tepi gambar (flood fill),
    #          plus lubang interior yang benar-benar #FF00FF murni.
    near = mag > 0.45
    lab, _ = ndimage.label(near)
    border = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    bg = np.isin(lab, border[border > 0])
    pure = (r > 0.9) & (b > 0.9) & (g < 0.12)
    bg |= pure
    alpha = np.ones_like(r)
    alpha[bg] = 0.0
    # fringe: hanya piksel yang menempel ke background
    edge = ndimage.binary_dilation(bg, iterations=2) & ~bg
    fringe = edge & (mag > 0.18)
    alpha[fringe] = np.clip(1.0 - (mag[fringe] - 0.18) / 0.27, 0, 1)
    # despill: kurangi warna magenta hanya di piksel tepi
    spill = np.where(edge, np.clip(mag, 0, 0.45), 0)
    r2 = np.clip(r - spill, 0, 1)
    b2 = np.clip(b - spill, 0, 1)
    rgba = np.dstack([r2, g, b2, alpha])
    return rgba


def components(rgba: np.ndarray, min_area: int = 1500, dilate: int = 6):
    """Bounding box objek-objek terpisah di sprite sheet (urut baris lalu kolom)."""
    mask = rgba[..., 3] > 0.5
    mask = ndimage.binary_dilation(mask, iterations=dilate)
    lab, n = ndimage.label(mask)
    boxes = []
    for sl in ndimage.find_objects(lab):
        h = sl[0].stop - sl[0].start
        w = sl[1].stop - sl[1].start
        if h * w >= min_area:
            boxes.append((sl[0].start, sl[1].start, sl[0].stop, sl[1].stop))
    return boxes


def grid_order(boxes, cols: int):
    """Urutkan objek sheet seperti membaca: per baris (berdasar titik tengah), lalu kiri->kanan."""
    boxes = sorted(boxes, key=lambda b: (b[0] + b[2]) / 2)
    rows = [boxes[i:i + cols] for i in range(0, len(boxes), cols)]
    return [b for row in rows for b in sorted(row, key=lambda b: (b[1] + b[3]) / 2)]


def crop_alpha(rgba: np.ndarray, box=None) -> np.ndarray:
    if box is not None:
        y0, x0, y1, x1 = box
        rgba = rgba[y0:y1, x0:x1]
    ys, xs = np.where(rgba[..., 3] > 0.5)
    return rgba[ys.min(): ys.max() + 1, xs.min(): xs.max() + 1]


def to_pixel(rgba: np.ndarray, target_h: int = None, target_w: int = None) -> Image.Image:
    h, w = rgba.shape[:2]
    if target_h is None:
        target_h = max(1, round(h * target_w / w))
    if target_w is None:
        target_w = max(1, round(w * target_h / h))
    # premultiply supaya warna tepi tidak bocor saat downscale
    pm = rgba.copy()
    pm[..., :3] *= pm[..., 3:4]
    im = Image.fromarray((pm * 255).astype(np.uint8), "RGBA")
    small = np.asarray(im.resize((target_w, target_h), Image.BOX)).astype(np.float32) / 255.0
    a = small[..., 3:4]
    rgb = np.where(a > 1e-4, small[..., :3] / np.maximum(a, 1e-4), 0)
    alpha = (a > 0.5).astype(np.float32)                       # tepi tajam (pixel art)
    out = np.dstack([np.clip(rgb, 0, 1), alpha])
    return Image.fromarray((out * 255).astype(np.uint8), "RGBA")


def make_seamless(img: Image.Image, size: int) -> Image.Image:
    """Offset 50% lalu blend silang -> tile tanpa garis sambungan."""
    a = np.asarray(img.convert("RGB").resize((size, size), Image.BOX)).astype(np.float32)
    shifted = np.roll(np.roll(a, size // 2, 0), size // 2, 1)
    y, x = np.mgrid[0:size, 0:size]
    # bobot: 1 di tengah gambar asli, 0 di tepinya
    wy = 1 - np.abs((y + 0.5) / size * 2 - 1)
    wx = 1 - np.abs((x + 0.5) / size * 2 - 1)
    w = np.clip(np.minimum(wy, wx) * 2.2, 0, 1)[..., None]
    out = a * w + shifted * (1 - w)
    # gelapkan sedikit agar karakter lebih terbaca (pilar "ramai tapi terbaca")
    out *= 0.82
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGB")


def pad(img: Image.Image, n: int = 2) -> Image.Image:
    """Tambah margin transparan supaya outline (rim) dari shader tidak terpotong."""
    out = Image.new("RGBA", (img.width + 2 * n, img.height + 2 * n), (0, 0, 0, 0))
    out.paste(img, (n, n))
    return out


def save(img: Image.Image, rel: str):
    if img.mode == "RGBA" and not rel.startswith(("Icons/", "Tiles/")):
        img = pad(img)
    p = OUT / rel
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p)
    # preview diperbesar 4x (nearest) untuk video / laporan
    PREVIEW.mkdir(parents=True, exist_ok=True)
    img.resize((img.width * 4, img.height * 4), Image.NEAREST).save(PREVIEW / rel.replace("/", "_"))
    print(f"  -> {rel:32s} {img.width}x{img.height}")


def single(raw: Path, name: str, rel: str, h: int):
    print(name)
    rgba = chroma_key(Image.open(raw / name))
    save(to_pixel(crop_alpha(rgba), target_h=h), rel)


def sheet(raw: Path, name: str, items, cols: int, dilate: int = 6):
    """items: list (rel_path, target_h) sesuai urutan objek di sheet."""
    print(name)
    rgba = chroma_key(Image.open(raw / name))
    boxes = components(rgba, dilate=dilate)
    if len(boxes) != len(items):
        raise SystemExit(f"{name}: ditemukan {len(boxes)} objek, diharapkan {len(items)}")
    boxes = grid_order(boxes, cols)
    for box, (rel, h) in zip(boxes, items):
        save(to_pixel(crop_alpha(rgba, box), target_h=h), rel)


def main(raw: Path):
    single(raw, "02_knight_refined.png", "Characters/brann.png", 40)
    single(raw, "07_nenek_wira.png", "Characters/nenek_wira.png", 44)
    single(raw, "03_slime.png", "Enemies/slime.png", 22)
    single(raw, "04_bat.png", "Enemies/bat.png", 22)
    single(raw, "05_skeleton.png", "Enemies/skeleton.png", 38)
    single(raw, "06_slime_king.png", "Enemies/slime_king.png", 92)
    sheet(raw, "09_props.png", [
        ("Props/pine.png", 72), ("Props/dead_oak.png", 64), ("Props/boulder.png", 34),
        ("Props/mushrooms.png", 26), ("Props/gravestone.png", 32), ("Props/thorn_bush.png", 28)], cols=3)
    sheet(raw, "11_fx.png", [
        ("FX/xp_gem.png", 12), ("FX/arrow.png", 7), ("FX/campfire.png", 30), ("FX/chest.png", 26)], cols=2, dilate=24)
    # ikon: potong tile 3x3 (tile ungu ikut dipertahankan sebagai bingkai kartu)
    print("10_icons.png")
    rgba = chroma_key(Image.open(raw / "10_icons.png"))
    names = ["sword", "arrow", "lightning", "thorns", "might", "haste", "heart", "swift", "magnet"]
    boxes = components(rgba, dilate=2)
    if len(boxes) != 9:
        raise SystemExit(f"icons: ditemukan {len(boxes)} tile")
    boxes = grid_order(boxes, 3)
    for box, n in zip(boxes, names):
        save(to_pixel(crop_alpha(rgba, box), target_h=32, target_w=32), f"Icons/{n}.png")
    print("08_ground.png")
    save(make_seamless(Image.open(raw / "08_ground.png"), 128), "Tiles/ground.png")
    # key art untuk menu utama (tidak di-pixel-kan ulang, cukup resize)
    print("12_keyart.png")
    ka = Image.open(raw / "12_keyart.png").convert("RGB").resize((960, 540), Image.LANCZOS)
    (OUT / "UI").mkdir(parents=True, exist_ok=True)
    ka.save(OUT / "UI" / "keyart.png")
    print("  -> UI/keyart.png 960x540")


if __name__ == "__main__":
    main(Path(sys.argv[1]))
