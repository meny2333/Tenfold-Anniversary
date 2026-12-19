#!/usr/bin/env python3
"""Record the frozen reconstruction on a continuous 60-fps reference grid.

Run prepare, pilot, render, encode, verify in that order. Each run keeps its
logs and outputs on disk; existing evidence is never overwritten.
"""
import argparse
import fcntl
import json
import os
from pathlib import Path
import shutil
import subprocess
import time

PROJECT = Path('/home/meny/Code/DLMTP-Template')
ROOT = Path('/home/meny/.cache/opencode/canterlot-rerecording-60fps')
FROZEN = Path('/home/meny/.cache/opencode/dfr.m8TgUi/blue-city-moon-material-231849-paired-checkpoint/frozen-level')
REFERENCE = Path('/home/meny/.cache/opencode/df-original-recovery-bGRvnj/reference.mp4')
UNITY = '/home/meny/Unity/Hub/Editor/6000.3.23f1/Editor/UnityDLMTP'
LEVEL = Path('Assets/Levels/BV1o4sB6vE77')
RECORDER = Path('Reconstruction/Core/Editor/DFReferenceRecording60.cs')
COPY = ROOT / 'render-project'
LOCK = Path('/home/meny/.cache/opencode/UnityDLMTP-DLMTP-Template.lock')
FPS, COUNT, DURATION = 60, 9660, 161


def write_json(path, value):
    with path.open('x') as f:
        json.dump(value, f, ensure_ascii=False, indent=2)
        f.write('\n')


def logged(name, command):
    write_json(ROOT / f'{name}.command.json', command)
    with (ROOT / f'{name}.log').open('x') as log:
        result = subprocess.run(command, stdout=log, stderr=subprocess.STDOUT)
    (ROOT / f'{name}.exit').write_text(f'{result.returncode}\n')
    if result.returncode:
        raise RuntimeError(f'{name} failed with exit {result.returncode}; see {ROOT / (name + ".log")}')


def probe(path):
    return json.loads(subprocess.check_output([
        'ffprobe', '-v', 'error', '-show_streams', '-show_format', '-of', 'json', str(path)]))


def no_unity():
    result = subprocess.run(['pgrep', '-x', 'UnityDLMTP'], capture_output=True, text=True)
    if result.returncode != 1:
        raise RuntimeError(f'UnityDLMTP must be absent before this run: {result.stdout.strip()} (pgrep {result.returncode})')


def prepare():
    ROOT.mkdir()
    (ROOT / 'temp').mkdir()
    with LOCK.open('a') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        no_unity()
        COPY.mkdir()
        # Btrfs reflinks are independent files; Unity cannot write into the
        # working project through a shared hardlink or directory symlink.
        logged('copy-project', ['cp', '-a', '--reflink=always', '--',
            *[str(PROJECT / p) for p in ('Assets', 'Packages', 'ProjectSettings')], str(COPY)])
        (COPY / 'Library').mkdir()
        logged('copy-package-cache', ['cp', '-a', '--reflink=always', '--',
            *[str(PROJECT / 'Library' / p) for p in ('PackageCache', 'PackageManager', 'ShaderCache')], str(COPY / 'Library')])
        shutil.rmtree(COPY / LEVEL)  # Only the just-created task-owned copy.
        logged('copy-frozen', ['cp', '-a', '--reflink=always', '--', str(FROZEN), str(COPY / LEVEL)])
        logged('frozen-before', ['diff', '-qr', '--', str(FROZEN), str(COPY / LEVEL)])
        for suffix in ('', '.meta'):
            shutil.copy2(str(PROJECT / LEVEL / RECORDER) + suffix, str(COPY / LEVEL / RECORDER) + suffix)
    write_json(ROOT / 'reference.ffprobe.json', probe(REFERENCE))
    write_json(ROOT / 'inputs.json', {
        'project': str(PROJECT), 'renderProject': str(COPY), 'frozenLevel': str(FROZEN),
        'reference': str(REFERENCE), 'fps': FPS, 'frameCount': COUNT, 'durationSeconds': DURATION,
        'size': [1920, 1080], 'timeRule': 'referenceSeconds = outputFrame / 60.0',
        'audio': 'Reference audio from t=0, trimmed to 161 seconds, no speed change',
        'initialFrozenLevelDiffExit': 0,
    })
    print(f'Prepared {COPY}', flush=True)


def render(pilot):
    name = 'pilot' if pilot else 'render'
    folder = ROOT / name
    if folder.exists():
        folder = ROOT / (name + '-' + time.strftime('%H%M%S'))
    folder.mkdir()
    env = dict(os.environ, DISPLAY=':0', TMPDIR=str(ROOT / 'temp'), TMP=str(ROOT / 'temp'), TEMP=str(ROOT / 'temp'),
               DF_CAPTURE_DIR=str(folder / 'frames'), DF_CAPTURE_FIRST_FRAME='2040' if pilot else '0',
               DF_CAPTURE_FRAME_COUNT='120' if pilot else str(COUNT))
    command = [UNITY, '-quit', '-batchmode', '-projectPath', str(COPY), '-executeMethod',
               'DLMTP.DistortedFate.Reconstruction.DFReferenceRecording60.Run', '-logFile', str(folder / 'unity.log')]
    write_json(folder / 'command.json', {'argv': command, 'environment': {
        k: env[k] for k in ('DISPLAY', 'TMPDIR', 'TMP', 'TEMP', 'DF_CAPTURE_DIR', 'DF_CAPTURE_FIRST_FRAME', 'DF_CAPTURE_FRAME_COUNT')}})
    with LOCK.open('a') as lock, (folder / 'console.log').open('x') as console:
        fcntl.flock(lock, fcntl.LOCK_EX)
        no_unity()
        shutil.copy2(PROJECT / LEVEL / RECORDER, COPY / LEVEL / RECORDER)
        started = time.monotonic()
        process = subprocess.Popen(command, env=env, cwd=COPY, stdout=console, stderr=subprocess.STDOUT)
        print(f'{name}: UnityDLMTP pid={process.pid}', flush=True)
        offset = 0
        while True:
            code = process.poll()
            if (folder / 'unity.log').exists():
                with (folder / 'unity.log').open(errors='replace') as log:
                    log.seek(offset)
                    for line in log:
                        if '[DF_RECORD_60]' in line or 'error CS' in line or 'executeMethod' in line and 'exception' in line:
                            print(line.strip(), flush=True)
                    offset = log.tell()
            if code is not None:
                break
            time.sleep(2)
        (folder / 'unity.exit').write_text(f'{code}\n')
        write_json(folder / 'process.json', {'pid': process.pid, 'exit': code, 'wallSeconds': time.monotonic() - started})
    if code:
        raise RuntimeError(f'Unity exit {code}; see {folder / "unity.log"}')
    summary = validate_frames(folder / 'frames', 2040 if pilot else 0, 120 if pilot else COUNT)
    write_json(folder / 'timeline-check.json', summary)
    print(json.dumps(summary, indent=2), flush=True)


def validate_frames(folder, first, count):
    rows = [json.loads(s) for s in (folder / 'frames.jsonl').read_text().splitlines()]
    recording = json.loads((folder / 'recording.json').read_text())
    assert recording['complete'] and recording['cameraRenderCalls'] == count
    assert len(rows) == count and len(list(folder.glob('frame_*.png'))) == count
    max_error = 0
    for i, row in enumerate(rows):
        n = first + i
        assert row['outputFrame'] == n and row['cameraRenderOrdinal'] == i + 1
        assert abs(row['referenceSeconds'] - n / FPS) < 1e-10
        assert row['referenceFrame30'] == n / 2
        max_error = max(max_error, abs(row['evaluatedReferenceSeconds'] - n / FPS))
        assert abs(row['shaderReferenceSeconds'] - n / FPS) < 2e-5
        path = folder / f'frame_{n:06d}.png'
        assert row['file'] == path.name and path.stat().st_size == row['pngBytes']
        with path.open('rb') as png:
            header = png.read(24)
        assert header[:8] == b'\x89PNG\r\n\x1a\n'
        assert int.from_bytes(header[16:20], 'big') == 1920 and int.from_bytes(header[20:24], 'big') == 1080
    assert max_error < 2e-5
    return {'passed': True, 'frames': count, 'firstFrame': first, 'firstSeconds': first / FPS,
            'lastSeconds': (first + count - 1) / FPS, 'durationSeconds': count / FPS,
            'maxFloatEvaluationErrorSeconds': max_error, 'cameraRenderCalls': count,
            'pngBytes': recording['pngBytes'], 'elapsedRenderSeconds': recording['elapsedRenderSeconds']}


def encode():
    validate_frames(ROOT / 'render/frames', 0, COUNT)
    logged('encode-unity', ['ffmpeg', '-nostdin', '-hide_banner', '-n', '-threads', '4',
        '-framerate', '60', '-start_number', '0', '-i', str(ROOT / 'render/frames/frame_%06d.png'),
        '-threads', '2', '-i', str(REFERENCE), '-map', '0:v:0', '-map', '1:a:0',
        '-vf', 'scale=in_range=full:out_range=tv:out_color_matrix=bt709,'
        'setparams=range=limited:color_primaries=bt709:color_trc=bt709:colorspace=bt709',
        '-c:v', 'libx264', '-preset', 'fast', '-crf', '18', '-threads', '6', '-pix_fmt', 'yuv420p',
        '-color_range', 'tv', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709',
        '-fps_mode', 'passthrough', '-video_track_timescale', '60000',
        '-af', 'atrim=end=161,asetpts=PTS-STARTPTS', '-c:a', 'aac', '-b:a', '192k',
        '-t', '161', '-movflags', '+faststart', str(ROOT / 'unity-60fps.mp4')])
    print('Encoded unity-60fps.mp4', flush=True)
    logged('encode-comparison', ['ffmpeg', '-nostdin', '-hide_banner', '-n', '-threads', '3',
        '-i', str(REFERENCE), '-threads', '3', '-i', str(ROOT / 'unity-60fps.mp4'),
        '-filter_complex_threads', '4', '-filter_complex',
        "[0:v]fps=60,scale=960:540,setsar=1,drawtext=text='Reference 30 fps':x=18:y=18:fontsize=24:fontcolor=white:box=1:boxcolor=black@0.55[r];"
        "[1:v]scale=960:540,setsar=1,drawtext=text='Unity 60 fps':x=18:y=18:fontsize=24:fontcolor=white:box=1:boxcolor=black@0.55[u];"
        '[r][u]hstack=inputs=2,setparams=range=limited:color_primaries=bt709:color_trc=bt709:colorspace=bt709[v]',
        '-map', '[v]', '-map', '1:a:0', '-c:v', 'libx264',
        '-preset', 'fast', '-crf', '18', '-threads', '6', '-pix_fmt', 'yuv420p', '-fps_mode', 'passthrough',
        '-color_range', 'tv', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709',
        '-video_track_timescale', '60000', '-c:a', 'copy', '-t', '161', '-movflags', '+faststart',
        str(ROOT / 'comparison-60fps.mp4')])
    print('Encoded comparison-60fps.mp4', flush=True)


def verify():
    checks = {}
    for name in ('unity-60fps', 'comparison-60fps'):
        path = ROOT / (name + '.mp4')
        info = probe(path)
        write_json(ROOT / (name + '.ffprobe.json'), info)
        video = next(s for s in info['streams'] if s['codec_type'] == 'video')
        audio = next(s for s in info['streams'] if s['codec_type'] == 'audio')
        assert video['avg_frame_rate'] == video['r_frame_rate'] == '60/1'
        assert int(video['nb_frames']) == COUNT and float(video['duration']) == DURATION
        assert [video['width'], video['height']] == ([1920, 1080] if name == 'unity-60fps' else [1920, 540])
        assert video['color_space'] == video['color_transfer'] == video['color_primaries'] == 'bt709'
        assert video['color_range'] == 'tv'
        assert abs(float(audio['duration']) - DURATION) < 1 / 44100
        raw = subprocess.check_output(['ffprobe', '-v', 'error', '-threads', '4', '-select_streams', 'v:0',
            '-show_frames', '-show_entries', 'frame=best_effort_timestamp_time', '-of', 'json', str(path)])
        timestamps = [float(f['best_effort_timestamp_time']) for f in json.loads(raw)['frames']]
        assert len(timestamps) == COUNT
        error = max(abs(t - i / FPS) for i, t in enumerate(timestamps))
        assert error < 1e-6
        checks[name] = {'decodedFrames': len(timestamps), 'fps': '60/1', 'videoSeconds': float(video['duration']),
                        'audioSeconds': float(audio['duration']), 'maxPtsErrorSeconds': error,
                        'colorSpace': video['color_space'], 'colorRange': video['color_range'],
                        'dimensions': [video['width'], video['height']]}
    # A content comparison is required here because frozen-version identity is
    # part of this recording's contract. The only permitted additions are the recorder.
    logged('frozen-after', ['diff', '-qr', '--exclude=DFReferenceRecording60.cs',
        '--exclude=DFReferenceRecording60.cs.meta', '--', str(FROZEN), str(COPY / LEVEL)])
    write_json(ROOT / 'video-checks.json', checks)
    print(json.dumps(checks, indent=2), flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('stage', choices=['prepare', 'pilot', 'render', 'encode', 'verify'])
    stage = parser.parse_args().stage
    if stage == 'prepare':
        prepare()
    elif stage in ('pilot', 'render'):
        render(stage == 'pilot')
    elif stage == 'encode':
        encode()
    else:
        verify()
