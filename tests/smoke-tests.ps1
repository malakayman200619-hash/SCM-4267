# SCM-4267 Automated Tests
$ErrorActionPreference = "Stop"

$BaseUrl = "http://localhost:5183"
$Passed = 0
$Failed = 0

function Test-Result {
    param([string]$Name, [bool]$Success)

    if ($Success) {
        Write-Host "[PASS] $Name" -ForegroundColor Green
        $script:Passed++
    }
    else {
        Write-Host "[FAIL] $Name" -ForegroundColor Red
        $script:Failed++
    }
}

Write-Host "=================================="
Write-Host " SCM-4267 Automated Tests"
Write-Host "=================================="

# 1. Admin Login
$loginBody = @{
    username = "admin"
    password = "Admin123"
} | ConvertTo-Json

$login = Invoke-RestMethod `
    -Uri "$BaseUrl/api/auth/login" `
    -Method Post `
    -ContentType "application/json" `
    -Body $loginBody

$adminToken = $login.token
$adminHeaders = @{ Authorization = "Bearer $adminToken" }

Test-Result "Admin Login" (
    -not [string]::IsNullOrWhiteSpace($adminToken)
)

# 2. REST GET
try {
    Invoke-RestMethod -Uri "$BaseUrl/api/orders" -Headers $adminHeaders | Out-Null
    Test-Result "REST GET Orders" $true
}
catch {
    Test-Result "REST GET Orders" $false
}

# 3. REST CREATE
$orderId = $null

try {
    $newOrder = @{
        customerName = "Automated Test"
        resourceId = "4267-R1"
        quantity = 2
    } | ConvertTo-Json

    $created = Invoke-RestMethod `
        -Uri "$BaseUrl/api/orders" `
        -Method Post `
        -Headers $adminHeaders `
        -ContentType "application/json" `
        -Body $newOrder

    $orderId = $created.id

    Test-Result "REST POST Create Order" ($orderId -gt 0)
}
catch {
    Test-Result "REST POST Create Order" $false
}

# 4. REST GET BY ID
if ($orderId) {
    try {
        $found = Invoke-RestMethod `
            -Uri "$BaseUrl/api/orders/$orderId" `
            -Headers $adminHeaders

        Test-Result "REST GET Order By ID" ($found.id -eq $orderId)
    }
    catch {
        Test-Result "REST GET Order By ID" $false
    }
}

# 5. REST UPDATE
if ($orderId) {
    try {
        $updateBody = @{
            customerName = "Updated Automated Test"
            resourceId = "4267-R1"
            quantity = 3
        } | ConvertTo-Json

        $updated = Invoke-RestMethod `
            -Uri "$BaseUrl/api/orders/$orderId" `
            -Method Put `
            -Headers $adminHeaders `
            -ContentType "application/json" `
            -Body $updateBody

        Test-Result "REST PUT Update Order" ($updated.quantity -eq 3)
    }
    catch {
        Test-Result "REST PUT Update Order" $false
    }
}

# 6. Business Rule: R1 must retain at least 2 units
try {
    $invalidOrder = @{
        customerName = "Business Rule Test"
        resourceId = "4267-R1"
        quantity = 4286
    } | ConvertTo-Json

    $rejected = $false

    try {
        Invoke-RestMethod `
            -Uri "$BaseUrl/api/orders" `
            -Method Post `
            -Headers $adminHeaders `
            -ContentType "application/json" `
            -Body $invalidOrder | Out-Null
    }
    catch {
        $status = [int]$_.Exception.Response.StatusCode
        $rejected = ($status -eq 400)
    }

    Test-Result "Business Rule Rejects Invalid Quantity" $rejected
}
catch {
    Test-Result "Business Rule Rejects Invalid Quantity" $false
}

# 7. User Login and Role Authorization
try {
    $userBody = @{
        username = "user"
        password = "User123"
    } | ConvertTo-Json

    $userLogin = Invoke-RestMethod `
        -Uri "$BaseUrl/api/auth/login" `
        -Method Post `
        -ContentType "application/json" `
        -Body $userBody

    $userHeaders = @{ Authorization = "Bearer $($userLogin.token)" }

    $forbidden = $false

    try {
        Invoke-RestMethod `
            -Uri "$BaseUrl/api/orders/$orderId" `
            -Method Put `
            -Headers $userHeaders `
            -ContentType "application/json" `
            -Body (@{
                customerName = "Unauthorized"
                resourceId = "4267-R1"
                quantity = 3
            } | ConvertTo-Json) | Out-Null
    }
    catch {
        $status = [int]$_.Exception.Response.StatusCode
        $forbidden = ($status -eq 403)
    }

    Test-Result "Non-Admin PUT Rejected (403)" $forbidden
}
catch {
    Test-Result "Non-Admin PUT Rejected (403)" $false
}

# 8. Invalid JWT
try {
    $invalidHeaders = @{ Authorization = "Bearer invalid-token" }
    $rejected = $false

    try {
        Invoke-RestMethod `
            -Uri "$BaseUrl/api/orders" `
            -Headers $invalidHeaders | Out-Null
    }
    catch {
        $status = [int]$_.Exception.Response.StatusCode
        $rejected = ($status -eq 401)
    }

    Test-Result "Invalid JWT Rejected (401)" $rejected
}
catch {
    Test-Result "Invalid JWT Rejected (401)" $false
}

# 9. SOAP WSDL
try {
    $wsdl = Invoke-WebRequest `
        -Uri "$BaseUrl/OrderService.asmx?wsdl" `
        -UseBasicParsing

    Test-Result "SOAP WSDL" ($wsdl.StatusCode -eq 200)
}
catch {
    Test-Result "SOAP WSDL" $false
}

# 10. REST DELETE
if ($orderId) {
    try {
        Invoke-RestMethod `
            -Uri "$BaseUrl/api/orders/$orderId" `
            -Method Delete `
            -Headers $adminHeaders | Out-Null

        Test-Result "REST DELETE Order" $true
    }
    catch {
        Test-Result "REST DELETE Order" $false
    }
}

Write-Host ""
Write-Host "=================================="
Write-Host " Test Summary"
Write-Host "=================================="
Write-Host "Passed: $Passed"
Write-Host "Failed: $Failed"