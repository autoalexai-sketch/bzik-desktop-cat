#!/usr/bin/env python3
"""Second pass over friends/*/*.png, after make_public_friends.py.

1. Removes the leftover lilac floor shadow, which glowed on dark desktops.
2. Closes the pinholes where eye highlights had been cut out with the background.
3. Makes the climber's body solid.
4. Redraws the blink in idle.png (frames 20-23): the eye is filled from the
   skin around it and a lid line is drawn on top.
Run once on fresh strips: python3 tools/polish_friends.py [character ...]
"""
import os
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "friends")
W = 304
LINE = {"star": (74, 42, 24), "knot": (16, 44, 104), "climber": (58, 44, 52)}
EYE_ROWS = {"star": (.3, .72), "knot": (.3, .72), "climber": (.26, .5)}   # where to look for eyes, share of the height


def drop_shadow(f, name):
    a = f.astype(np.float32)
    ys = np.where((a[..., 3] > 20).any(axis=1))[0]
    low = np.zeros(a.shape[:2], bool)
    low[int(ys[0] + (ys[-1] - ys[0]) * 0.66):] = True
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    # The star is yellow (little blue), the rope is teal (little red); the shadow is neither.
    if name == "climber":                               # the shadow is light and lilac; the jacket is blue, with less red than green
        keep = 1 - np.clip((b - g - 5) / 8, 0, 1) * np.clip((b - 95) / 30, 0, 1) * np.clip((r - g + 14) / 8, 0, 1)
    else:
        grey = b / np.maximum(r, 1) if name == "star" else r / np.maximum(g, 1)
        keep = np.clip((0.74 - grey) / 0.12, 0, 1)
    a[..., 3] = np.where(low, a[..., 3] * keep, a[..., 3])
    labels, count = ndimage.label(a[..., 3] > 40)
    if count > 1:
        sizes = ndimage.sum(np.ones_like(labels), labels, range(1, count + 1))
        body = ndimage.binary_dilation(labels == 1 + int(np.argmax(sizes)), iterations=2)
        a[..., 3] *= body
    # When the body leans, the mouth and cheeks get low enough to pass for a shadow. Put them back.
    solid = ndimage.binary_fill_holes(a[..., 3] >= 235)
    labels, count = ndimage.label(solid & (a[..., 3] < 235))
    for i in range(1, count + 1):
        spot = labels == i
        if spot.sum() <= 80 and f[..., 3][spot].min() >= 235:
            a[..., 3][spot] = f[..., 3][spot]
    return a.astype(np.uint8)


def fill_pinholes(f):
    a = f.astype(np.float32)
    labels, count = ndimage.label(a[..., 3] < 235)
    sizes = ndimage.sum(np.ones_like(labels), labels, range(1, count + 1))
    solid = ndimage.binary_fill_holes(a[..., 3] >= 235)
    for i, size in enumerate(sizes, 1):
        spot = labels == i
        if size <= 40 and solid[spot].all():            # small and enclosed: a highlight, not a gap under an arm
            k = a[..., 3:][spot] / 255
            a[..., :3][spot] = a[..., :3][spot] * k + 250 * (1 - k)
            a[..., 3][spot] = 255
    return a.astype(np.uint8)


def make_solid(f):
    """The climber's skin is close to the lilac background, so parts of him came out see-through."""
    a = f.copy()
    inside = ndimage.binary_fill_holes(a[..., 3] >= 200)
    inside = ndimage.binary_erosion(ndimage.binary_closing(inside, iterations=2), iterations=1) | (a[..., 3] >= 200)
    weak = inside & (a[..., 3] < 255)
    labels, count = ndimage.label(inside & (a[..., 3] < 30))
    lost = np.zeros(weak.shape, bool)
    for i in range(1, count + 1):
        spot = labels == i
        if spot.sum() > 60:                             # a real gap, e.g. under an arm
            weak &= ~spot
        else:
            lost |= spot
    a[..., :3] = cv2.inpaint(a[..., :3].copy(), (lost * 255).astype(np.uint8), 3, cv2.INPAINT_TELEA)
    a[..., 3][weak] = 255
    return a


def eyes(f, rows):
    a = f.astype(int)
    ys, xs = np.where(a[..., 3] > 60)
    x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
    dark = (a[..., :3].max(axis=2) < 135) & (a[..., 1] < 78) & (a[..., 3] > 200)
    box = np.zeros_like(dark)
    box[int(y0 + (y1 - y0) * rows[0]):int(y0 + (y1 - y0) * rows[1]), int(x0 + (x1 - x0) * .28):int(x0 + (x1 - x0) * .72)] = True
    labels, count = ndimage.label(ndimage.binary_closing(dark & box, iterations=1))
    blobs = []
    for i in range(1, count + 1):
        y, x = np.where(labels == i)
        if np.ptp(y) >= np.ptp(x):                      # eyes are tall, the mouth is wide
            blobs.append((len(x), x.mean(), y.mean(), np.ptp(x) + 1, np.ptp(y) + 1))
    return [b[1:] for b in sorted(blobs, reverse=True)[:2]]


def blink(f, name, closed):
    found = eyes(f, EYE_ROWS[name])
    assert len(found) == 2, (name, found)
    w, h = min(e[2] for e in found), min(e[3] for e in found)
    found = [(x, y, w, h) for x, y, _, _ in found]     # both eyes close alike
    mask = np.zeros(f.shape[:2], np.uint8)
    for x, y, w, h in found:
        cv2.ellipse(mask, (round(x), round(y)), (round(w / 2 + 2.5), round(h / 2 + 2.5)), 0, 0, 360, 255, -1)
    skin = cv2.inpaint(f[..., :3].copy(), mask, 4, cv2.INPAINT_TELEA)
    out = f.copy()
    S = 8
    line = Image.new("L", (f.shape[1] * S, f.shape[0] * S))
    d = ImageDraw.Draw(line)
    for x, y, w, h in found:
        edge = y + h * (0.12 if closed else -0.08)      # how far the lid has come down
        rows = np.arange(f.shape[0])[:, None]
        lid = (mask > 0) & (np.abs(np.arange(f.shape[1])[None] - x) < w) & ((rows < edge) | closed)
        out[..., :3][lid] = skin[lid]
        r = w * 0.68
        d.arc([(x - r) * S, (edge - r * .75) * S, (x + r) * S, (edge + r * .75) * S], 20, 160, fill=255, width=round(1.9 * S))
    m = np.asarray(line.resize((f.shape[1], f.shape[0]), Image.LANCZOS)).astype(float)[..., None] / 255
    out[..., :3] = (out[..., :3] * (1 - m) + np.array(LINE[name]) * m).astype(np.uint8)
    return out


for name in sys.argv[1:] or LINE:
    for pose in ("idle", "move", "sleep", "call", "tap"):
        path = os.path.join(ROOT, name, pose + ".png")
        strip = np.asarray(Image.open(path).convert("RGBA"))
        frames = [drop_shadow(fill_pinholes(strip[:, i:i + W]), name) for i in range(0, strip.shape[1], W)]
        if name == "climber":
            frames = [make_solid(f) for f in frames]
        if pose == "idle":
            # Breathing is symmetric: frames 16..13 stand exactly like 20..23, but with open eyes.
            for k, twin in zip((20, 21, 22, 23), (16, 15, 14, 13)):
                frames[k] = blink(frames[twin], name, k in (21, 22))
        Image.fromarray(np.concatenate(frames, axis=1), "RGBA").save(path, optimize=True)
        print(name, pose, len(frames))
