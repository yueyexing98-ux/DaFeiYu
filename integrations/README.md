# 让大肥鱼记下你的 Agent 用量

启动挂件。在「··· → Token 用量 → 全部来源」中检查应用是否已经出现。如果应用原本就有可识别的日志，直接使用即可。仅在缺少兼容日志时接入下面的一种方式。首次启用前和暂停期间的回复不会计入。

## Python 3.10+ 或 Node.js

将同目录的模块放在应用能导入的位置。在一次回复完成、取得最终用量时调用一次。

```python
from dafeiyu import record

record("My Agent", reply.id, usage.input_tokens, usage.output_tokens,
       cached_tokens=usage.input_tokens_details.cached_tokens)
```

```js
import { record } from "./dafeiyu.mjs";

record("My Agent", reply.id, usage.input_tokens, usage.output_tokens,
       {cachedTokens: usage.input_tokens_details.cached_tokens});
```

两个模块只使用标准库。它们将回复标识转为摘要，并追加一行 UTF-8 JSON 到当前用户的 `~/.dafeiyu/usage/`。可以让写入端与挂件进程共用一个 `DAFEIYU_USAGE_DIR`。不需要网络服务。模块不会读取聊天内容。计量失败时请单独记录错误，避免重试模型请求。

- 应用名固定，例如 My Agent。请勿把模型名、密钥、用户或项目路径写作应用名。通过 Claude Code 调用 MiniMax 仍计入 Claude Code。
- 输入数包含读缓存及写缓存，输出数包含推理。缺少缓存细分时省略可选参数。若供应商另列缓存，请先加进总输入，再把读取部分填入缓存参数。
- 相同应用使用同一个稳定的回复标识，重复写入或更新只保留较大总数。不同标识无法去重。不要把每次流式增量或整个会话的累计值当作一次回复。
- 默认使用当前时刻。延迟上报应传入原始 Unix 毫秒时间，Python 用 `timestamp_ms`，Node.js 用 `timestampMs`。

## 其他语言

在上述目录创建自己的 `.jsonl` 或 `.ndjson` 文件，一条回复一行，末尾换行。请使用实际时间和用量，以下是结构示例。

```json
{"agent":"My Agent","response_id":"reply-123","timestamp":1790000000000,"usage":{"input_tokens":300,"output_tokens":25,"input_tokens_details":{"cached_tokens":40}}}
```

示例合计 325 Token，其中 40 个缓存 Token 已含在 300 个输入里。也可写 OpenAI 的 prompt_tokens 和 completion_tokens、Anthropic 分列缓存字段，或单独给出 total_tokens。缺失时间、稳定标识、有效总量或计数自相矛盾的记录会被跳过。

支持按行导出的 OTLP/JSON traces。每行一个带 resourceSpans 的对象，使用 gen_ai.agent.name 或 service.name、gen_ai.response.id 或 spanId、时间戳和 gen_ai.usage.input_tokens、gen_ai.usage.output_tokens 等属性。请只导出带用量的模型调用，避免父子跨度重复。挂件不会开启 OTLP 收集服务。

挂件还会在用户主目录的隐藏应用目录、.config、.local/share 以及系统应用数据目录下检查 sessions、usage、conversations、chats 等常见会话目录。通用日志按所属应用归类。封闭客户端如未提供真实计量记录或回调，挂件无法自动统计。
