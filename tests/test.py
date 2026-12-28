"""Smoke tests using synthetic LCF fragments only, never real saves."""
from pathlib import Path
import subprocess
import tempfile

build = Path(__file__).resolve().parents[1] / "bin"


def varint(n):
    parts = [n & 127]
    while n > 127:
        n >>= 7
        parts.append(128 | (n & 127))
    return bytes(reversed(parts))


def chunk(key, payload):
    return varint(key) + varint(len(payload)) + payload


def sample(speed=2, done=True, face=b"le batteur"):
    flags = bytes(222) + bytes([done, 0])
    data = b"\x0bLcfSaveData"
    data += chunk(100, chunk(21, face) + b"\0")
    system = chunk(31, varint(len(flags))) + chunk(32, flags)
    data += chunk(101, system + chunk(72, b"OFF - test") + b"\0")
    data += chunk(104, chunk(11, varint(235)) + chunk(37, bytes([speed])) + b"\0")
    return data + b"".join(chunk(i, b"\0") for i in (108, 109, 111, 113, 114))


def run(path):
    return subprocess.run([exe, "--batch", path], timeout=10).returncode


for exe in (build / "OFF-SaveFix.exe", build / "OFF-SaveFix-EN.exe"):
    with tempfile.TemporaryDirectory() as tmp:
        folder = Path(tmp)
        path = folder / "Save01.lsd"
        for raw, expected in [(sample(4), 0), (sample(3), 2), (sample(done=False), 2),
                              (sample(face=b"other"), 2), (sample()[:-1], 2), (b"", 2)]:
            path.write_bytes(raw)
            assert run(path) == expected
            assert path.read_bytes() == raw and not list(folder.glob("*.bak"))
        path.write_bytes(sample())
        assert run(path) == 1 and path.read_bytes() == sample(4)
        assert run(path) == 0
        backup, = folder.glob("*.bak")
        assert backup.read_bytes() == sample()
        print(exe.name, "PASS")
