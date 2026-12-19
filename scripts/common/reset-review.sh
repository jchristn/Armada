#!/usr/bin/env bash
# Throw the review environment away and start a new one. Takes the options of start-review.sh.
exec "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/start-review.sh" --reset "$@"
