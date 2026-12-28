@echo off
REM Сборка engine\batteryhub-engine.exe. Нужны Rust 1.99+ и Visual Studio Build Tools (C++).
cd /d "%~dp0"
if exist build rmdir /s /q build
mkdir build || exit /b 1
tar -xzf batteryhub-src.tar.gz -C build || exit /b 1
copy /y stream.rs build\batteryhub\src\bin\stream.rs >nul || exit /b 1
(echo.
echo [[bin]]
echo name = "batteryhub-engine"
echo path = "src/bin/stream.rs")>>build\batteryhub\Cargo.toml
if not defined CARGO_TARGET_DIR set CARGO_TARGET_DIR=%~dp0target
cd build\batteryhub
cargo build --release --locked --bin batteryhub-engine || exit /b 1
copy /y "%CARGO_TARGET_DIR%\release\batteryhub-engine.exe" "%~dp0batteryhub-engine.exe" >nul || exit /b 1
echo Done: engine\batteryhub-engine.exe
