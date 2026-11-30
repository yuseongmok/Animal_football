@echo off
setlocal
cd /d "%~dp0"
set "GAME_NODE=node"
where node >nul 2>nul
if errorlevel 1 set "GAME_NODE=C:\Program Files\WindowsApps\OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt\dependencies\node\bin\node.exe"
if not exist "node_modules\ws\package.json" (
  echo Please install dependencies first: npm install
  pause
  exit /b 1
)
echo Wild Kick - http://127.0.0.1:8787
echo Keep this window open while playing. Ctrl+C stops the server.
start "" http://127.0.0.1:8787
"%GAME_NODE%" server\local.mjs
pause
