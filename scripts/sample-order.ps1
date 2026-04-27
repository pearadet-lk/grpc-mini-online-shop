$correlationId = [guid]::NewGuid().ToString("N")

$body = @{
  userId = "11111111-1111-1111-1111-111111111111"
  email  = "demo@example.com"
  items  = @(
    @{
      productId = "22222222-2222-2222-2222-222222222222"
      name      = "Keyboard"
      quantity  = 1
      unitPrice = 49.99
    },
    @{
      productId = "33333333-3333-3333-3333-333333333333"
      name      = "Mouse"
      quantity  = 2
      unitPrice = 19.50
    }
  )
} | ConvertTo-Json -Depth 10

$headers = @{
  "x-correlation-id" = $correlationId
}

Write-Host "Sending order request with CorrelationId: $correlationId"

Invoke-RestMethod `
  -Method Post `
  -Uri "http://localhost:8080/api/orders" `
  -Headers $headers `
  -Body $body `
  -ContentType "application/json"
