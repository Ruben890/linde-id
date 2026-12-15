#!/usr/bin/env bash
set -euo pipefail

for topic in \
  document.uploaded.v2 document.quality.v2 document.extraction.v3 document.validation.v3 \
  document.uploaded.v1 document.quality.v1 document.extraction.v1 \
  document.extraction.v2 document.validation.v2
do
  /opt/kafka/bin/kafka-topics.sh --bootstrap-server kafka:19092 --create --if-not-exists \
    --partitions 1 --replication-factor 1 --topic "$topic"
done
