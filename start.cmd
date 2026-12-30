@echo off
setlocal
cd /d "%~dp0"
set "NODE_EXE=node"
where node.exe >nul 2>&1
if errorlevel 1 (
  set "NODE_EXE=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\node\bin\node.exe"
)
"%NODE_EXE%" threadkite.cjs
if errorlevel 1 (
  echo ThreadKite requires Node.js 24 or later. See README.md.
  pause
)
endlocal
