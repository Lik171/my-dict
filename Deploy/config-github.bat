@echo off
rem Start the dictionary server with the GitHub community repository configured.
set DICT_REPO_RAW=https://raw.githubusercontent.com/Lik171/my-dict/main/github-repo
set DICT_REPO_ISSUES=https://github.com/Lik171/my-dict/issues/new
call "%~dp0start-server.bat" %*
