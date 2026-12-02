#!/usr/bin/env bash
# Updates infrastructure, migrates the database, then starts the new version.
set -euo pipefail

group=$1
parameters=$2

deploy() {
  az deployment group create --resource-group "$group" --parameters "$parameters" --parameters "deployApp=$1" \
    --query properties.outputs.migrationJobName.value --output tsv
}

job=$(deploy false)
execution=$(az containerapp job start --name "$job" --resource-group "$group" --query name --output tsv)

status=Running
for _ in $(seq 90); do
  status=$(az containerapp job execution show --name "$job" --resource-group "$group" \
    --job-execution-name "$execution" --query properties.status --output tsv)
  case $status in
    Succeeded) break ;;
    Failed | Stopped | Degraded) break ;;
  esac
  sleep 10
done

if [[ $status != Succeeded ]]; then
  echo "Migration $execution ended as $status. The running version was not changed." >&2
  exit 1
fi

deploy true
