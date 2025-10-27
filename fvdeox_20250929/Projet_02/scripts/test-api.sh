#!/bin/bash

API_URL="http://localhost:5000/api"

echo "=========================================="
echo "Testing Product API"
echo "=========================================="

echo -e "\n1. GET all products:"
curl -s "$API_URL/products" | jq '.'

echo -e "\n2. GET product by ID (1):"
curl -s "$API_URL/products/1" | jq '.'

echo -e "\n3. GET low stock products:"
curl -s "$API_URL/products/low-stock" | jq '.'

echo -e "\n4. POST create new product:"
curl -s -X POST "$API_URL/products" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Test Product",
    "sku": "TEST-001",
    "description": "Created by test script",
    "quantity": 50,
    "price": 199.99,
    "category": "Test"
  }' | jq '.'

echo -e "\n5. GET products with pagination:"
curl -s "$API_URL/products?page=1&pageSize=3" | jq '.'

echo -e "\n=========================================="
echo "Tests completed!"
echo "=========================================="
