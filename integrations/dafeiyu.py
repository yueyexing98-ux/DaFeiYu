"""Optional local DaFeiYu usage writer. No external dependencies or networking."""
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import time


def record(agent: str, response_id: str, input_tokens: int, output_tokens: int,
           *, cached_tokens: int = 0, timestamp_ms: int | None = None) -> None:
    """One reply. Include cached tokens in input_tokens, reasoning in output_tokens."""
    if not isinstance(agent, str) or not re.fullmatch(r"[\w .+-]{1,48}", agent) or not any(c.isalpha() for c in agent):
        raise ValueError("Use the application name, with no personal paths or credentials")
    if not isinstance(response_id, str) or not response_id or len(response_id) > 384:
        raise ValueError("A stable reply ID is required")
    if any(type(n) is not int or not 0 <= n <= 10_000_000_000 for n in (input_tokens, output_tokens, cached_tokens)):
        raise ValueError("Integer token counts are required")
    if cached_tokens > input_tokens or not input_tokens + output_tokens:
        raise ValueError("Invalid token counts")
    stamp = time.time_ns() // 1_000_000 if timestamp_ms is None else timestamp_ms
    if type(stamp) is not int or not 10**12 <= stamp < 10**13:
        raise ValueError("Use the original event time in Unix milliseconds")
    data = {
        "agent": agent.strip(),
        "event_hash": base64.b64encode(hashlib.sha256(response_id.encode()).digest()[:18]).decode("ascii"),
        "timestamp": stamp,
        "usage": {"input_tokens": input_tokens, "output_tokens": output_tokens,
                  "input_tokens_details": {"cached_tokens": cached_tokens}},
    }
    inbox = Path(os.getenv("DAFEIYU_USAGE_DIR") or Path.home() / ".dafeiyu" / "usage")
    inbox.mkdir(mode=0o700, parents=True, exist_ok=True)
    # One append syscall and a per-process file keep concurrent agents separate.
    dest = inbox / f"usage-{stamp // 86400000}-{os.getpid()}.jsonl"
    fd = os.open(dest, os.O_WRONLY | os.O_CREAT | os.O_APPEND | getattr(os, "O_NOFOLLOW", 0), 0o600)
    try:
        with os.fdopen(fd, "ab", closefd=False, buffering=0) as out:
            payload = (json.dumps(data, ensure_ascii=False, separators=(",", ":")) + "\n").encode()
            if out.write(payload) != len(payload):
                raise OSError("Incomplete usage record")
    finally:
        os.close(fd)
