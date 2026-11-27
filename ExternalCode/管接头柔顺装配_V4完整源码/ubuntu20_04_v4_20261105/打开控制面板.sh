#!/usr/bin/env bash
set -e
cd -- "$(dirname -- "$0")"
if [ ! -x .venv/bin/python ]; then
  echo "请先按使用方法.txt创建虚拟环境并安装依赖。"
  exit 1
fi
exec .venv/bin/python run.py panel
