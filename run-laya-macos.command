#!/bin/zsh
# run-laya-macos.command — 准备并运行可选的本地 Laya 服务。
# 学习与使用：先读环境与依赖检查；模型准备步骤见 docs/LAYA_LOCAL.md。
# 相关指南：CONTRIBUTING.md、tools/README.md。

set -euo pipefail
cd "${0:A:h}"

if [[ "$(uname -s)" != Darwin || "$(uname -m)" != arm64 ]]; then
  print -u2 "Laya MLX requires an Apple Silicon Mac."
  exit 1
fi
if ! command -v uv >/dev/null 2>&1; then
  print -u2 "Install uv first, then run this command again."
  exit 1
fi

export UV_CACHE_DIR="$PWD/.build-cache/uv-cache"
export UV_PYTHON_INSTALL_DIR="$PWD/.build-cache/uv-python"
export HF_HOME="$PWD/.build-cache/hf"
if [[ ! -x .build-cache/laya-venv/bin/python ]]; then
  uv venv --python 3.12 .build-cache/laya-venv
fi
if ! .build-cache/laya-venv/bin/python -c 'import laya_mlx' 2>/dev/null; then
  uv pip install --python .build-cache/laya-venv/bin/python 'laya-mlx==0.2.0'
fi
print "Starting local Laya MLX on 127.0.0.1:18772. Keep this window open during the match."
exec .build-cache/laya-venv/bin/python -u tools/laya_server.py
