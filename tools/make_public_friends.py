#!/usr/bin/env python3
"""Build public friend strips: Zvezdochka the star, Uzelok the rope bow.

Original characters drawn for the public version so they do not resemble
any company logo. Pose sheets were generated with Muse Image (Meta) on
28.12.2026 from the owner's descriptions:
  Zvezdochka - chubby yellow five-pointed star with rosy cheeks;
  Uzelok - turquoise thick rope tied in a bow, rope ends instead of arms.
This script cuts the lilac background, aligns every frame to 304x268
with the ground at y=232, and expands the 6 poses into smooth cycles:
idle 24 (breathing + blink), move 12, sleep 24 (seated, eyes closed,
nodding), call 12, tap 8. Output replaces friends/star/*.png and
friends/knot/*.png in place.
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MEDIA = os.path.expanduser("~/workspace/imagine_media")
SHEETS = {
    "star": "media-generation-create-a-clean-3-columns-by-2-0-547221ef-9486-434a-8c4e-a661897136da.webp",
    "knot": "media-generation-create-a-clean-3-columns-by-2-0-7e525dfd-c7d3-421e-bf59-eb7b5c1e2489.webp",
    # Bzik himself: the climber assistant, turquoise helmet and orange rope.
    "climber": "media-generation-create-a-clean-3-columns-by-2-0-ea76de5d-d786-49c3-9eb0-90e108524b33.webp",
}
POSES = ["sit", "move", "sleep", "call", "tap-a", "step"]
EYES = {"star": [(0.44, 0.46), (0.64, 0.46)],
        "knot": [(0.45, 0.51), (0.61, 0.51)],
        "climber": [(0.46, 0.35), (0.67, 0.35)]}
CELL_W, CELL_H, GROUND, HEIGHT = 304, 268, 232, 103  # friends are half Bzik height (owner, 28.12.2026)


def cutout(cell):
    a = np.asarray(cell.convert("RGB")).astype(np.int16)
    # Pale lilac background measured from the sheet corners.
    bg = np.array([230, 218, 240])
    dist = np.sqrt(((a - bg) ** 2).sum(axis=2))
    alpha = np.clip((dist - 12) * 10, 0, 255).astype(np.uint8)
    mask = ndimage.binary_opening(alpha > 90, iterations=2)
    labels, count = ndimage.label(mask)
    if count:  # largest blob only: drops motion marks, hearts, shadow
        sizes = ndimage.sum(mask, labels, range(1, count + 1))
        mask = labels == (1 + int(np.argmax(sizes)))
    mask = ndimage.binary_closing(mask, iterations=2)
    feather = ndimage.gaussian_filter(mask.astype(float), 1.2)
    alpha = np.minimum(alpha, (feather * 255).astype(np.uint8))
    img = Image.fromarray(np.dstack([a.astype(np.uint8), alpha]), "RGBA")
    return img.crop(img.getchannel("A").point(
        lambda v: 255 if v > 24 else 0).getbbox())


def place(sprite):
    scale = min(HEIGHT / sprite.height, (CELL_W - 24) / sprite.width)
    sprite = sprite.resize((round(sprite.width * scale),
                            round(sprite.height * scale)), Image.LANCZOS)
    frame = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
    frame.alpha_composite(sprite, ((CELL_W - sprite.width) // 2,
                                   GROUND - sprite.height))
    return frame


def eyes_of(frame, folder):
    bbox = frame.getchannel("A").point(lambda v: 255 if v > 10 else 0).getbbox()
    x0, y0, x1, y1 = bbox
    return [(x0 + (x1 - x0) * fx, y0 + (y1 - y0) * fy, 7, 9)
            for fx, fy in EYES[folder]]


def blink(frame, eyes, amount):
    img = frame.copy()
    d = ImageDraw.Draw(img)
    px = frame.load()
    for x, y, w, h in eyes:
        skin = px[min(frame.width - 1, int(x + w + 5)), int(y)][:3]
        d.ellipse([x - w * 0.78, y - h * 0.64,
                   x + w * 0.78, y - h * 0.64 + h * amount + 3],
                  fill=skin + (255,))
        if amount > 0.55:
            d.arc([x - w * 0.72, y - h * 0.45, x + w * 0.72, y + h * 0.35],
                  start=15, end=165, fill=(80, 55, 40, 255), width=3)
    return img


def transform(frame, dx=0.0, dy=0.0, tilt=0.0, squash=1.0):
    sprite = frame.crop(frame.getchannel("A").point(
        lambda v: 255 if v > 10 else 0).getbbox())
    sprite = sprite.resize((round(sprite.width * (2 - squash) ** 0.5),
                            round(sprite.height * squash)), Image.LANCZOS)
    if tilt:
        sprite = sprite.rotate(tilt, resample=Image.BICUBIC, expand=True)
    out = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
    out.alpha_composite(sprite, (round(CELL_W / 2 - sprite.width / 2 + dx),
                                 round(GROUND - sprite.height + dy)))
    return out


def cycles(poses, folder):
    sit, move, sleep = poses["sit"], poses["move"], poses["sleep"]
    call, tap_a, step = poses["call"], poses["tap-a"], poses["step"]
    tap_b = tap_a.transpose(Image.FLIP_LEFT_RIGHT)
    eyes = eyes_of(sit, folder)
    out = {}
    idle = []
    for i in range(24):
        t = i / 24 * 2 * math.pi
        frame = sit
        if i in (20, 23):
            frame = blink(sit, eyes, 0.55)
        elif i in (21, 22):
            frame = blink(sit, eyes, 1.0)
        idle.append(transform(frame, dy=math.sin(t) * 2.2,
                              tilt=math.sin(t) * 1.1,
                              squash=1 + math.sin(t) * 0.014))
    out["idle"] = idle
    moving = []
    for i in range(12):
        t = i / 12 * 2 * math.pi
        bounce = abs(math.sin(t))
        moving.append(transform(move if (i // 3) % 2 == 0 else step,
                                dy=-bounce * 13, tilt=math.sin(t) * 4.5,
                                squash=1 - (1 - bounce) * 0.05))
    out["move"] = moving
    sleeping = []
    for i in range(24):
        breath = math.sin(i / 24 * 2 * math.pi)
        sleeping.append(transform(sleep, dy=-breath * 2.6,
                                  tilt=breath * 2.4,
                                  squash=1 + breath * 0.028))
    out["sleep"] = sleeping
    out["call"] = [transform(call, dy=-abs(math.sin(i / 12 * 2 * math.pi)) * 6,
                             tilt=math.sin(i / 12 * 2 * math.pi) * 4.0)
                   for i in range(12)]
    tapping = []
    for i in range(8):
        phase = i % 4
        if phase == 2:
            tapping.append(transform(sit, dy=3.5, squash=0.975))
        elif phase == 3:
            tapping.append(transform(sit, dy=0.5))
        else:
            tapping.append(transform(tap_a if i < 4 else tap_b,
                                     dy=-2 - phase * 2))
    out["tap"] = tapping
    return out


def main():
    for folder, filename in SHEETS.items():
        sheet = Image.open(os.path.join(MEDIA, filename))
        cw, ch = sheet.width // 3, sheet.height // 2
        poses = {}
        for i, pose in enumerate(POSES):
            cell = sheet.crop(((i % 3) * cw, (i // 3) * ch,
                               (i % 3 + 1) * cw, (i // 3 + 1) * ch))
            poses[pose] = place(cutout(cell))
        for state, frames in cycles(poses, folder).items():
            strip = Image.new("RGBA", (CELL_W * len(frames), CELL_H),
                              (0, 0, 0, 0))
            for i, frame in enumerate(frames):
                strip.alpha_composite(frame, (i * CELL_W, 0))
            path = os.path.join(ROOT, "friends", folder, state + ".png")
            strip.save(path)
            print(folder, state, len(frames), strip.size)


if __name__ == "__main__":
    main()
