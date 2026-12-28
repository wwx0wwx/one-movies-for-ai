#!/bin/bash
set -e
ROOT="${ONEMOVIES_BUILD_ROOT:-/home/onemovies-rebrand}"
for i in $(seq 1 180); do
  if gh auth status >/dev/null 2>&1; then break; fi
  sleep 5
done
gh auth status
gh auth setup-git
cd "$ROOT/git-repo"
git push origin main
git tag -f v4.10.3.0-onemovies4
git push -f origin v4.10.3.0-onemovies4
cd "$ROOT"
ASSETS="dist/onemovies-server_4.10.3.0+onemovies4_amd64.deb dist/onemovies-server-docker-4.10.3.0-onemovies4-amd64.tar.gz dist/README.md dist/DOCKER_README.md dist/AI_DEPLOY_PROMPT.md dist/VERIFICATION.md dist/RELEASE_NOTES.md dist/SHA256SUMS dist/docker-compose.yml"
if gh release view v4.10.3.0-onemovies4 -R wwx0wwx/one-movies-for-ai >/dev/null 2>&1; then
  gh release upload v4.10.3.0-onemovies4 $ASSETS -R wwx0wwx/one-movies-for-ai --clobber
else
  gh release create v4.10.3.0-onemovies4 $ASSETS -R wwx0wwx/one-movies-for-ai --title "OneMovies 4.10.3.0+onemovies4" --notes-file dist/RELEASE_NOTES.md
fi
echo "RELEASE_DONE"
