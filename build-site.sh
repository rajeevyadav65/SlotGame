#!/bin/sh
# Publishes the Unity WebGL build if it is committed, otherwise the HTML5 demo.
set -e
rm -rf public && mkdir public
if [ -f Build/WebGL/index.html ]; then
  cp -r Build/WebGL/. public
else
  cp demo/index.html public
  cp -r Assets/UI public/art
  cp -r Assets/Sounds public/sounds
fi
