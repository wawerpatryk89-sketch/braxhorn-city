"""rays along the car's axes against a triangle soup (no rtree here): the hit nearest the ray's origin and its normal"""
import numpy as np


def promien(T, x, y, kier):
    """T: (n,3,3) triangles; a ray at (x, y) along -z (kier='F', from the front) or +z ('T', from the back);
    returns (point, normal toward the ray's origin) or None"""
    a, b, c = T[:, 0, :2], T[:, 1, :2], T[:, 2, :2]
    v0, v1 = b - a, c - a; p = np.array([x, y]) - a
    den = v0[:, 0] * v1[:, 1] - v1[:, 0] * v0[:, 1]; ok = np.abs(den) > 1e-14
    l1 = np.where(ok, (p[:, 0] * v1[:, 1] - v1[:, 0] * p[:, 1]) / np.where(ok, den, 1), -1)
    l2 = np.where(ok, (v0[:, 0] * p[:, 1] - p[:, 0] * v0[:, 1]) / np.where(ok, den, 1), -1)
    hit = ok & (l1 >= 0) & (l2 >= 0) & (l1 + l2 <= 1)
    if not hit.any(): return None
    h = np.nonzero(hit)[0]; z = T[h, 0, 2] + l1[h] * (T[h, 1, 2] - T[h, 0, 2]) + l2[h] * (T[h, 2, 2] - T[h, 0, 2])
    k = h[np.argmax(z)] if kier == "F" else h[np.argmin(z)]; zk = z.max() if kier == "F" else z.min()
    n = np.cross(T[k, 1] - T[k, 0], T[k, 2] - T[k, 0]); n /= np.linalg.norm(n) + 1e-12
    if (n[2] < 0) == (kier == "F"): n = -n
    return np.array([x, y, zk]), n
