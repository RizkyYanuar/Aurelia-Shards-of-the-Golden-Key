import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _env_common as env


def generate():
    tile = env.Parts("LantaiBatu")
    w, h = env.TILE_SIZE, env.FLOOR_THICKNESS
    env.tiles(tile, (0,0,0), w, w, 5)
    tile.finish()
    env.collider("LantaiBatu_col", (0,0,-h/2), (w,w,h))


def main():
    return env.build("lantai_batu", generate, (4,-6,5))


if __name__ == "__main__":
    main()
