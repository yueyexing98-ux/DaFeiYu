/** Optional local DaFeiYu usage writer for Node.js. No dependencies or networking. */
import { createHash } from "node:crypto";
import { appendFileSync, mkdirSync, constants } from "node:fs";
import { homedir } from "node:os";
import { join } from "node:path";

/** One completed reply. Cached tokens are part of input, reasoning is part of output. */
export function record(agent, responseId, inputTokens, outputTokens,
                       { cachedTokens = 0, timestampMs = Date.now() } = {}) {
  if (typeof agent !== "string" || !/^[\p{L}\p{N} ._+-]{1,48}$/u.test(agent) || !/\p{L}/u.test(agent))
    throw new TypeError("Use the application name, with no personal paths or credentials");
  if (typeof responseId !== "string" || !responseId || responseId.length > 384)
    throw new TypeError("A stable reply ID is required");
  if (![inputTokens, outputTokens, cachedTokens].every(n => Number.isSafeInteger(n) && n >= 0 && n <= 1e10)
      || cachedTokens > inputTokens || !(inputTokens + outputTokens))
    throw new RangeError("Invalid token counts");
  if (!Number.isSafeInteger(timestampMs) || timestampMs < 1e12 || timestampMs >= 1e13)
    throw new RangeError("Use the original event time in Unix milliseconds");

  const evt = {
    agent: agent.trim(),
    event_hash: createHash("sha256").update(responseId).digest().subarray(0, 18).toString("base64"),
    timestamp: timestampMs,
    usage: { input_tokens: inputTokens, output_tokens: outputTokens,
             input_tokens_details: { cached_tokens: cachedTokens } }
  };
  const inbox = process.env.DAFEIYU_USAGE_DIR || join(homedir(), ".dafeiyu", "usage");
  mkdirSync(inbox, { recursive: true, mode: 0o700 });
  const file = "usage-" + Math.floor(timestampMs / 86400000) + "-" + process.pid + ".jsonl";
  appendFileSync(join(inbox, file), JSON.stringify(evt) + "\n", {
    flag: constants.O_WRONLY | constants.O_APPEND | constants.O_CREAT | (constants.O_NOFOLLOW || 0), mode: 0o600
  });
}
