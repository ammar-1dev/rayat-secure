param([ValidateRange(1,65535)][int]$PgPort=5432,[string]$PgAdmin='postgres')
# One maintained installer; fresh names avoid clashes and saved state supports resume.
& "$PSScriptRoot\setup-new.ps1" -PgPort $PgPort -PgAdmin $PgAdmin
