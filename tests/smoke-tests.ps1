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
# 6.5 Insufficient Capacity and State Unchanged
try {
    $beforeOrders = @(Invoke-RestMethod `
        -Uri "$BaseUrl/api/orders" `
        -Headers $adminHeaders).Count

    $rejected = $false

    try {
        $insufficientOrder = @{
            customerName = "Insufficient Capacity Test"
            resourceId = "4267-R2"
            quantity = 4293
        } | ConvertTo-Json

        Invoke-RestMethod `
            -Uri "$BaseUrl/api/orders" `
            -Method Post `
            -Headers $adminHeaders `
            -ContentType "application/json" `
            -Body $insufficientOrder | Out-Null
    }
    catch {
        $status = [int]$_.Exception.Response.StatusCode
        $rejected = ($status -eq 400)
    }

    $afterOrders = @(Invoke-RestMethod `
        -Uri "$BaseUrl/api/orders" `
        -Headers $adminHeaders).Count

    Test-Result "Insufficient Capacity Rejected" $rejected
    Test-Result "Rejected Order Leaves State Unchanged" ($beforeOrders -eq $afterOrders)
}
catch {
    Test-Result "Insufficient Capacity Test" $false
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
# 8.5 Missing JWT
try {
    $rejected = $false

    try {
        Invoke-RestMethod `
            -Uri "$BaseUrl/api/orders" | Out-Null
    }
    catch {
        $status = [int]$_.Exception.Response.StatusCode
        $rejected = ($status -eq 401)
    }

    Test-Result "Missing JWT Rejected (401)" $rejected
}
catch {
    Test-Result "Missing JWT Rejected (401)" $false
}
# 8.6 SOAP Valid Response
try {
    $soapClient = [System.Net.Http.HttpClient]::new()

    $soapXml = @"
<?xml version="1.0" encoding="utf-8"?>
<soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
  <soap:Body>
    <GetAvailability xmlns="http://tempuri.org/">
      <resourceId>4267-R1</resourceId>
    </GetAvailability>
  </soap:Body>
</soap:Envelope>
"@

    $soapContent = [System.Net.Http.StringContent]::new(
        $soapXml,
        [System.Text.Encoding]::UTF8,
        "text/xml"
    )

    $soapContent.Headers.Add(
        "SOAPAction",
        '"http://tempuri.org/IOrderSoapService/GetAvailability"'
    )

    $soapResponse = $soapClient.PostAsync(
        "$BaseUrl/OrderService.asmx",
        $soapContent
    ).GetAwaiter().GetResult()

    $soapBody = $soapResponse.Content.ReadAsStringAsync().
        GetAwaiter().GetResult()

    $soapSuccess = (
        $soapResponse.IsSuccessStatusCode -and
        $soapBody.Contains("4267-R1") -and
        $soapBody.Contains("AvailableCapacity")
    )

    Test-Result "SOAP Valid Availability Response" $soapSuccess

    # 8.7 SOAP Fault
    $badSoapXml = $soapXml.Replace(
        "4267-R1",
        "INVALID-ID"
    )

    $badSoapContent = [System.Net.Http.StringContent]::new(
        $badSoapXml,
        [System.Text.Encoding]::UTF8,
        "text/xml"
    )

    $badSoapContent.Headers.Add(
        "SOAPAction",
        '"http://tempuri.org/IOrderSoapService/GetAvailability"'
    )

    $faultResponse = $soapClient.PostAsync(
        "$BaseUrl/OrderService.asmx",
        $badSoapContent
    ).GetAwaiter().GetResult()

    $faultBody = $faultResponse.Content.ReadAsStringAsync().
        GetAwaiter().GetResult()

    $faultDetected = (
        [int]$faultResponse.StatusCode -eq 500 -and
        $faultBody.Contains("Fault") -and
        $faultBody.Contains("INVALID-ID")
    )

    Test-Result "SOAP Invalid Resource Fault" $faultDetected

    $soapClient.Dispose()
}
catch {
    Test-Result "SOAP Valid Availability Response" $false
    Test-Result "SOAP Invalid Resource Fault" $false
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