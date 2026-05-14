$ErrorActionPreference = 'Stop'
dotnet test -c Release --no-build --logger "trx;LogFileName=test-results.trx"
