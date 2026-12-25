@echo off
setlocal
cd /d "%~dp0"
if exist release rmdir /s /q release
dotnet publish src\Encore -c Release --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true --artifacts-path release\build -o release\Encore -v q --nologo
if errorlevel 1 exit /b 1
rmdir /s /q release\build
copy /y LICENSE.md release\Encore >nul
copy /y THIRD-PARTY-NOTICES.md release\Encore >nul
powershell -NoProfile -Command "$version = (Get-Item release\Encore\Encore.exe).VersionInfo.ProductVersion; Compress-Archive release\Encore\* \"release\Encore-$version.zip\"; Get-FileHash \"release\Encore-$version.zip\" | Select-Object Hash, Path | Format-List"
