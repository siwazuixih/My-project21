#!/usr/bin/env bash
set -e
cd -- "$(dirname -- "$0")"
sudo apt update
sudo apt install -y python3 python3-venv python3-pip python3-tk
python3 -m venv .venv
.venv/bin/python -m pip install -r requirements.txt
.venv/bin/python run.py check
.venv/bin/python run.py test
exec .venv/bin/python run.py panel
