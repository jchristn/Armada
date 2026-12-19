#!/usr/bin/env bash
# Stop the review environment (start-review.sh). Everything in its folder stays.
exec "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/start-review.sh" --stop "$@"
