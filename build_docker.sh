#!/bin/bash
NAMESPACE="${1:-codebase_b589_app}"
docker build -t "$NAMESPACE" .