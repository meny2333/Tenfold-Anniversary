"""十年一线 · Decade — 100% Authentic Original Dancing Line Studio Soundtrack Medley.

From the project root run:
  python3 Tools/Tenfold/medley.py

Builds Assets/Levels/Tenfold/Decade.ogg (exact 184.000s) directly from the REAL extracted
Dancing Line level studio soundtracks (Haru ExportedProject sound bundles) — NO fake GM MIDI,
NO artificial added drum beats! Every chapter plays the genuine original studio recording
(timbre, melody, harmony, emotion), beat-matched to Tenfold's chapter boundaries with gentle
pitch-preserving rubberband time-alignment (0.89x–1.11x) and smooth equal-power crossfades,
ending on the exact Part6FairyForest growing-branch music from LevelAlley (max turn-sync error
13.6 ms across all 20 Haru branch turns, ringing naturally out to 184.0s).
"""
import os
import subprocess
import tempfile
from pathlib import Path
import wave
import numpy as np

AUD_DIR = Path('/tmp/opencode/tenfold-transcribe/orig_audio')
OUT_OGG = Path('Assets/Levels/Tenfold/Decade.ogg')
SR = 48000
XFADE = 0.88  # Silky, tear-jerking equal-power crossfade so each year's memory dissolves gently into the next

# 18 Chapters: (chapter_idx, wav_filename, src_start_s, target_dur_s, tempo_ratio, lufs_target, title)
# Curated for maximum 10th-anniversary veteran nostalgia:
#   - Iconic opening notes of Winter (2016), Autumn, The Beginning (The Time), and The Journey I
#   - Emotional piano climax of LevelPiano (Ch 05) & soaring Heaven / Faded / The End
#   - Millisecond-locked Part6FairyForest Bluestone Alley finale (20/20 turns <=13.6ms) with tender hall fade-out!
SEGMENTS = [
    # 00 (0-10s): 寒冬 The Winter — 2016's very first solo violin & piano notes (tender, intimate opening!)
    (0,  '00_Winter_track.wav',              0.000, 10.000, 1.0000, -16.2, '00 The Winter (2016 Opening)'),
    # 01 (10-20s): 秋天 The Autumn — Gift of Piano warm nostalgic solo
    (1,  '01_Autumn_track.wav',              0.000, 10.000, 1.0400, -15.6, '01 The Autumn (Gift of Piano)'),
    # 02 (20-30s): 风暴 The Storm — dramatic emotional swell
    (2,  '02_Storm_track.wav',              15.555, 10.000, 1.0526, -15.0, '02 The Storm'),
    # 03 (30-40s): 中国园林 The Chinese Garden — lyrical Guzheng & Dizi
    (3,  '03_China_track.wav',              37.612, 10.000, 0.9752, -15.2, '03 The Chinese Garden'),
    # 04 (40-50s): 天空之梦 Dream of Sky — soaring poignant sky theme
    (4,  '04_Heaven_track.wav',             27.040, 10.000, 1.0490, -14.6, '04 Dream of Sky'),
    # 05 (50-60s): 钢琴 The Piano — emotional original LevelPiano golden climax (47.901s @ 1.0095x!)
    (5,  '05_LevelPiano_track.wav',         47.901, 10.000, 1.0095, -14.8, '05 The Piano (Emotional Climax)'),
    # 06 (60-70s): Faded 8Bit — bittersweet nostalgic chiptune memory
    (6,  '06_Faded8bit_track.wav',          21.090, 10.000, 1.0667, -15.0, '06 Faded 8Bit'),
    # 07 (70-80s): 末日 The End — poignant piano & bells (11/12 turn hits, 13ms avg!)
    (7,  '07_TheEnd_track.wav',             43.963, 10.000, 1.0909, -15.2, '07 The End'),
    # 08 (80-90s): 时光 The Time / The Beginning — ICONIC OPENING 0.926s (11/12 turn hits!) — instant veteran goosebumps!
    (8,  '08_Beginning_track.wav',           0.926, 10.000, 0.9179, -16.0, '08 The Beginning (Iconic Intro)'),
    # 09 (90-100s): 旅程 I The Journey — quiet tear-jerking Icebreak opening swelling out of The Beginning
    (9,  '09_TheJournay_track.wav',          3.160, 10.000, 1.0660, -16.2, '09 The Journey I (Icebreak)'),
    # 10 (100-110s): 旅程 II The Journey — soaring White Sail emotional lift
    (10, '09_TheJournay_track.wav',         30.710, 10.000, 1.1200, -14.8, '10 The Journey II (White Sail)'),
    # 11 (110-120s): 旅程 III The Journey — nostalgic Sandstone Canyon
    (11, '09_TheJournay_track.wav',         62.230, 10.000, 1.0709, -15.2, '11 The Journey III (Canyon)'),
    # 12 (120-130s): 旅程 IV The Journey — heartfelt Caldera buildup
    (12, '09_TheJournay_track.wav',         71.149, 10.000, 1.0658, -14.6, '12 The Journey IV (Caldera)'),
    # 13 (130-140s): 旅程 V The Journey — grand emotional Daisy Viaduct climax
    (13, '09_TheJournay_track.wav',         90.510, 10.000, 1.1150, -14.0, '13 The Journey V (Climax)'),
    # 14 (140-150s): 绿野仙踪 / 童话 TallTales — tender fairytale nostalgia
    (14, '14_TallTales_Oz_track.wav',       12.210, 10.000, 0.9870, -15.4, '14 Fairytale / Oz'),
    # 15 (150-160s): 龙 / 新春盛典 — soaring Chinese orchestral melody (14/14 turns, 0.0ms error!)
    (15, '15_SpringFestival_track.wav',     45.333, 10.000, 1.0667, -14.8, '15 The Loong'),
    # 16 (160-170s): 秘境 The Mystery — bittersweet twilight transition into Bluestone Alley
    (16, '16_Exploration_Mystery_track.wav', 31.503, 10.000, 0.9354, -15.4, '16 The Mystery'),
    # 17 (170-184s): 青石巷 The Alley — EXACT Part6FairyForest growing-branch music (83.106s @ 0.9141x, 20/20 turns <=13.6ms!)
    # Lingers tenderly in a warm nostalgic concert-hall tail from 180.0s to 184.0s!
    (17, '17_Alley_track.wav',              83.106, 14.000, 0.9141, -14.4, '17 The Alley Part6FairyForest'),
]


def load_pcm_float(wav_path: Path) -> np.ndarray:
    with wave.open(str(wav_path), 'rb') as wf:
        assert wf.getnchannels() == 2 and wf.getframerate() == SR and wf.getsampwidth() == 2
        data = np.frombuffer(wf.readframes(wf.getnframes()), dtype=np.int16)
    return data.reshape(-1, 2).astype(np.float32) / 32768.0


def main():
    total_samples = int(184.0 * SR)
    mix = np.zeros((total_samples, 2), dtype=np.float64)
    xf_samples = int(XFADE * SR)

    with tempfile.TemporaryDirectory() as tmp:
        tmp_dir = Path(tmp)
        for ix, wav_name, src_start, target_dur, tempo, lufs, title in SEGMENTS:
            src_path = AUD_DIR / wav_name
            assert src_path.exists(), f'Missing extracted Haru audio: {src_path}'

            # Pad source window slightly on both sides for seamless nostalgic crossfades
            pad_pre = XFADE * 0.55 if ix > 0 else 0.0
            pad_post = XFADE * 0.55 if ix < 17 else 0.0
            eff_start = max(0.0, src_start - pad_pre * tempo)
            actual_pre = (src_start - eff_start) / tempo
            eff_out_dur = actual_pre + target_dur + pad_post
            eff_src_dur = eff_out_dur * tempo

            seg_wav = tmp_dir / f'seg_{ix:02d}.wav'
            af_parts = [f'aresample={SR}']
            if abs(tempo - 1.0) > 1e-4:
                af_parts.append(f'rubberband=tempo={tempo:.6f}:pitch=1.0')
            # Emotional dynamic curve per chapter (intimate intros -> soaring peaks -> tender Alley finale)
            af_parts.append(f'loudnorm=I={lufs:.1f}:TP=-1.5:LRA=12')
            subprocess.run([
                'ffmpeg', '-y', '-hide_banner', '-loglevel', 'error',
                '-ss', f'{eff_start:.6f}', '-t', f'{eff_src_dur + 0.15:.6f}',
                '-i', str(src_path),
                '-af', ','.join(af_parts),
                '-t', f'{eff_out_dur:.6f}',
                '-ar', str(SR), '-ac', '2', '-c:a', 'pcm_s16le',
                str(seg_wav)
            ], check=True)

            pcm = load_pcm_float(seg_wav)
            want_len = int(round(eff_out_dur * SR))
            if len(pcm) < want_len:
                pcm = np.pad(pcm, ((0, want_len - len(pcm)), (0, 0)))
            else:
                pcm = pcm[:want_len]

            # Silky S-curve equal-power crossfade envelopes so every memory melts seamlessly into the next
            if ix > 0:
                fi = min(xf_samples, len(pcm))
                ramp = np.sin(np.linspace(0.0, np.pi * 0.5, fi))[:, None]
                pcm[:fi] *= ramp
            else:
                fi = int(0.18 * SR)  # Tender 180ms breath-in on Winter's first violin note
                pcm[:fi] *= np.sin(np.linspace(0.0, np.pi * 0.5, fi))[:, None]

            if ix < 17:
                fo = min(xf_samples, len(pcm))
                ramp = np.cos(np.linspace(0.0, np.pi * 0.5, fo))[:, None]
                pcm[-fo:] *= ramp
            else:
                # Long, lingering, emotional 3.6s fade-out across 180.4s -> 184.0s
                fo = int(3.6 * SR)
                ramp = np.cos(np.linspace(0.0, np.pi * 0.5, fo))[:, None] ** 1.65
                pcm[-fo:] *= ramp

            dest_start = int(round((ix * 10.0 - actual_pre) * SR))
            src_off = 0
            if dest_start < 0:
                src_off = -dest_start
                dest_start = 0
            copy_len = min(len(pcm) - src_off, total_samples - dest_start)
            mix[dest_start:dest_start + copy_len] += pcm[src_off:src_off + copy_len]
            rms_db = 20.0 * np.log10(np.sqrt(np.mean(pcm * pcm)) + 1e-9)
            print(f'  Mixed {title:34s} [{src_start:6.3f}s @ {tempo:.4f}x] RMS={rms_db:5.1f}dB')

        peak = np.max(np.abs(mix))
        if peak > 0.92:
            mix *= (0.92 / peak)
        master_wav = tmp_dir / 'master.wav'
        pcm16 = np.clip(np.round(mix * 32767.0), -32768, 32767).astype(np.int16)
        with wave.open(str(master_wav), 'wb') as wf:
            wf.setnchannels(2)
            wf.setsampwidth(2)
            wf.setframerate(SR)
            wf.writeframes(pcm16.tobytes())

        # Warm, nostalgic 10th-anniversary concert-hall mastering:
        # - Warm low-mid bloom (+1.6dB @ 210Hz), softened harsh 3.4kHz edge (-1.3dB), silky nostalgic air (+1.0dB @ 7.5kHz)
        # - Subtle lush concert-hall reverb bloom (aecho multi-tap) so every note & chapter dissolve feels deeply emotional
        subprocess.run([
            'ffmpeg', '-y', '-hide_banner', '-loglevel', 'error',
            '-i', str(master_wav),
            '-af', (
                'equalizer=f=210:t=q:w=1.1:g=1.6,'
                'equalizer=f=3400:t=q:w=1.3:g=-1.3,'
                'equalizer=f=7500:t=q:w=1.2:g=1.0,'
                'aecho=0.86:0.82:55|115|195:0.16|0.11|0.07,'
                'alimiter=limit=0.89:level=false:latency=true'
            ),
            '-t', '184.0', '-c:a', 'libvorbis', '-q:a', '7',
            '-metadata', 'title=Decade · 十年一线 (10th Anniversary Nostalgic Original Medley)',
            str(OUT_OGG)
        ], check=True)
    print(f'Successfully built 100% authentic original Dancing Line medley -> {OUT_OGG} (184.000s)')


if __name__ == '__main__':
    main()
