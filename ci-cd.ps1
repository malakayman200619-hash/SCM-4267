# SCM-4267 CI/CD Automation Script

$ErrorActionPreference = "Stop"

New-Item -ItemType Directory -Force .\logs | Out-Null

$logFile = ".\logs\ci-cd.log"

Start-Transcript -Path $logFile -Append

try {
    Write-Host "=================================="
    Write-Host " SCM-4267 CI/CD PIPELINE"
    Write-Host "=================================="

    # Step 1: Build .NET Solution
    Write-Host "`n[1/5] Building .NET Solution..."

    dotnet build .\SCM-4267.slnx --configuration Release

    if ($LASTEXITCODE -ne 0) {
        throw "Dotnet build failed."
    }

    Write-Host "[PASS] .NET Build"

    # Step 2: Run Automated Tests
    Write-Host "`n[2/5] Running Automated Tests..."

    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke-tests.ps1

    if ($LASTEXITCODE -ne 0) {
        throw "Automated tests failed."
    }

    Write-Host "[PASS] Automated Tests"

    # Step 3: Build Docker Images
    Write-Host "`n[3/5] Building Docker Images..."

    docker build -t inventory-service:1.1 -f .\InventoryService\Dockerfile .

    if ($LASTEXITCODE -ne 0) {
        throw "Inventory Docker build failed."
    }

    docker build -t order-service:1.1 -f .\OrderService\Dockerfile .

    if ($LASTEXITCODE -ne 0) {
        throw "Order Docker build failed."
    }

    Write-Host "[PASS] Docker Images Built"

    # Step 4: Update Kubernetes Images
    Write-Host "`n[4/5] Updating Kubernetes Deployments..."

    kubectl set image deployment/inventory-service `
        inventory-service=inventory-service:1.1 `
        -n scm-4267

    if ($LASTEXITCODE -ne 0) {
        throw "Inventory deployment update failed."
    }

    kubectl set image deployment/order-service `
        order-service=order-service:1.1 `
        -n scm-4267

    if ($LASTEXITCODE -ne 0) {
        throw "Order deployment update failed."
    }

    # Step 5: Verify Deployment
    Write-Host "`n[5/5] Checking Deployment..."

    kubectl rollout status deployment/inventory-service -n scm-4267

    if ($LASTEXITCODE -ne 0) {
        throw "Inventory rollout failed."
    }

    kubectl rollout status deployment/order-service -n scm-4267

    if ($LASTEXITCODE -ne 0) {
        throw "Order rollout failed."
    }

    Write-Host "`n=================================="
    Write-Host " CI/CD PIPELINE SUCCESSFUL"
    Write-Host "=================================="
}
catch {
    Write-Host "`n[ERROR] $($_.Exception.Message)" -ForegroundColor Red
    throw
}
finally {
    Stop-Transcript
}