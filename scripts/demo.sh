#!/usr/bin/env bash
# Швидка демонстрація 5 сценаріїв через gateway. Запускати після `docker compose up -d`.
#   bash scripts/demo.sh            (за замовчуванням http://localhost:5000)
#   bash scripts/demo.sh http://інша-адреса
BASE="${1:-http://localhost:5000}"
post() {
  echo; echo "### $1"
  curl -s -X POST "$BASE/api/orders/$2" -H 'Content-Type: application/json' -d "$3"; echo
}

post "1. Класичний, успіх (iPhone x1)"            checkout-classic '{"customerId":"demo","productId":1,"quantity":1,"simulatePaymentFailure":false}'
post "2. Event-driven, успіх (iPhone x1)"         checkout         '{"customerId":"demo","productId":1,"quantity":1,"simulatePaymentFailure":false}'
post "3. Класичний, збій оплати"                  checkout-classic '{"customerId":"demo","productId":2,"quantity":1,"simulatePaymentFailure":true}'
post "4. Event-driven, збій оплати"               checkout         '{"customerId":"demo","productId":2,"quantity":1,"simulatePaymentFailure":true}'
post "5. Event-driven, немає товару (Ноутбук x3)" checkout         '{"customerId":"demo","productId":4,"quantity":3,"simulatePaymentFailure":false}'

echo; echo "Зачекайте ~2 с і дивіться Read Model:"
sleep 2
curl -s "$BASE/api/readmodel/orders"; echo
