"""Make spoken clips for the house menu's tiles (one WAV per tile name).

Run on the PC that has Qwen3-TTS (ROADWS3; see hub doc 349, section 3). NOT run yet: it was written in the cloud.

1. Run the game once with the mod (or copy the list yourself). The mod writes
   BepInEx/plugins/WobblyMods/voice/tile-names.txt, one tile label per line.
2. Make sure nothing else is using the GPU (hub rule #19), then, with the Qwen3-TTS environment's own python:

   D:\\ai-models\\game-tools\\qwen3-tts\\.venv\\Scripts\\python.exe -I tools\\voice\\make_tile_voice.py ^
       --names <path to tile-names.txt> --out <path to the voice folder>

   Add --only couch,lamp to test a couple first. Existing clips are skipped (--force to redo).
3. The clips are 16-bit WAV named by TileVoiceNames.Slug (for example "Big Fish Tank" -> big-fish-tank.wav),
   which is what the mod loads. Copy the whole voice folder next to the mod (plugins/WobblyMods/voice).

Open check: the model call below follows the Qwen3-TTS README (generate_voice_design). If it differs from
D:\\ai-models\\game-tools\\scripts\\qwen_tts_sample.py, copy the model-loading and generate lines from that script.
Each line is designed separately, so the voice may drift a little between tiles; the same description is used for all.
"""
import argparse
import os
import re
import sys

VOICE = ("A warm, cheerful woman reading to small children. Slow, clear and friendly, "
         "with a little smile in her voice. Say the words once, nothing extra.")
MODEL_DIR = r"D:\ai-models\game-tools\qwen3-tts\models"


def slug(label):
    """Same rule as WobblyMods.Core.TileVoiceNames.Slug: a-z and 0-9, other runs become one '-'."""
    return re.sub(r"[^a-z0-9]+", "-", label.lower()).strip("-")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--names", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--only", default="", help="comma-separated slugs to make")
    ap.add_argument("--force", action="store_true")
    ap.add_argument("--language", default="English")
    ap.add_argument("--model-dir", default=MODEL_DIR)
    ap.add_argument("--dry-run", action="store_true", help="list what would be made, load no model")
    a = ap.parse_args()

    with open(a.names, encoding="utf-8") as f:
        labels = [l.strip() for l in f if l.strip()]
    only = {s for s in a.only.split(",") if s}
    todo, seen = [], set()
    for label in labels:
        s = slug(label)
        if not s or s in seen or (only and s not in only):
            continue
        seen.add(s)
        if not a.force and os.path.exists(os.path.join(a.out, s + ".wav")):
            continue
        todo.append((label, s))
    print("%d clips to make, %d tile names in the list" % (len(todo), len(labels)))
    if a.dry_run or not todo:
        for label, s in todo:
            print("  %s -> %s.wav" % (label, s))
        return 0

    import torch
    import soundfile as sf
    from qwen_tts import Qwen3TTSModel

    os.makedirs(a.out, exist_ok=True)
    model = Qwen3TTSModel.from_pretrained(a.model_dir, device_map="cuda:0", dtype=torch.bfloat16,
                                          attn_implementation="sdpa")
    for i, (label, s) in enumerate(todo, 1):
        wavs, sr = model.generate_voice_design(text=label, language=a.language, instruct=VOICE)
        sf.write(os.path.join(a.out, s + ".wav"), wavs[0], sr, subtype="PCM_16")
        print("[%d/%d] %s.wav" % (i, len(todo), s))
    return 0


if __name__ == "__main__":
    sys.exit(main())
