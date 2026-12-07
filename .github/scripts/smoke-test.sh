#!/usr/bin/env bash
# Uygulamayı başlatır; ilan ekler, günceller, siler ve her adımda veritabanını kontrol eder.
set -euo pipefail
BASE=http://localhost:5080
JAR=$(mktemp)

dotnet run --project Kovan -c Release --no-build --urls "$BASE" > app.log 2>&1 &
APP=$!
trap 'kill $APP 2>/dev/null || true; echo "----- app.log -----"; tail -n 80 app.log' EXIT

for i in $(seq 1 60); do curl -fs "$BASE/" > /dev/null && break; sleep 1; done

check() { curl -fs -o /dev/null -w "%{http_code} $1\n" "$BASE$1"; }
for p in / /Market /Market/Listings/Details/1 /Market/Listings/Create /Market/Listings/Edit/1 \
         /Events /Topics /Carpool /Admin /Admin/Dashboard/Users /Admin/Dashboard/Database /Profile; do
  check "$p"
done

token() { curl -fs -c "$JAR" -b "$JAR" "$BASE$1" | grep -o 'name="__RequestVerificationToken" type="hidden" value="[^"]*"' | head -1 | sed 's/.*value="//;s/"$//'; }
rows() { curl -fs "$BASE/Admin/Dashboard/DatabaseData" > /tmp/rows.json; cat /tmp/rows.json; }
expect() { curl -fs "$BASE/Admin/Dashboard/DatabaseData" > /tmp/rows.json; if grep -qF "$1" /tmp/rows.json; then echo "OK: $2"; else echo "HATA: $2"; cat /tmp/rows.json; exit 1; fi; }

echo "== EKLEME (INSERT)"
T=$(token /Market/Listings/Create)
LOC=$(curl -s -o /dev/null -w "%{redirect_url}" -c "$JAR" -b "$JAR" -X POST "$BASE/Market/Listings/Create" \
  --data-urlencode "__RequestVerificationToken=$T" --data-urlencode "Type=Sale" \
  --data-urlencode "Title=Smoke Test Kitap" --data-urlencode "Description=Otomatik test için eklenen ilan; noktalı virgül ; içerir." \
  --data-urlencode "Category=CourseMaterial" --data-urlencode "Condition=İyi" --data-urlencode "CourseCode=yzm 3215" --data-urlencode "Price=99")
echo "redirect: $LOC"
ID=${LOC##*/}
expect "Smoke Test Kitap" "yeni ilan veritabanında (#$ID)"
expect '"kind":"INSERT"' "SQL günlüğünde INSERT var"

echo "== GÜNCELLEME (UPDATE)"
T=$(token "/Market/Listings/Edit/$ID")
curl -fs -o /dev/null -c "$JAR" -b "$JAR" -X POST "$BASE/Market/Listings/Edit/$ID" \
  --data-urlencode "__RequestVerificationToken=$T" --data-urlencode "Id=$ID" --data-urlencode "Type=Auction" \
  --data-urlencode "Title=Smoke Test Kitap guncel" --data-urlencode "Description=Otomatik test için eklenen ilan; güncellendi." \
  --data-urlencode "Category=Electronics" --data-urlencode "Condition=Yeni" --data-urlencode "CourseCode=" --data-urlencode "Price=150"
expect "Smoke Test Kitap guncel" "ilan veritabanında güncellendi"
expect '"kind":"UPDATE"' "SQL günlüğünde UPDATE var"
check "/Market/Listings/Details/$ID"
curl -fs "$BASE/Market?type=Auction&search=smoke" > /tmp/m.html; grep -q "Smoke Test" /tmp/m.html && echo "OK: filtre ile bulunuyor" || { echo "HATA: filtre"; exit 1; }

echo "== SİLME (DELETE)"
T=$(token "/Market/Listings/Details/$ID")
curl -fs -o /dev/null -c "$JAR" -b "$JAR" -X POST "$BASE/Market/Listings/Delete/$ID" --data-urlencode "__RequestVerificationToken=$T"
rows > /dev/null; if grep -q "\"title\":\"Smoke Test Kitap" /tmp/rows.json; then echo "HATA: ilan silinmedi"; exit 1; fi
echo "OK: ilan veritabanından silindi"
expect '"kind":"DELETE"' "SQL günlüğünde DELETE var"
test "$(curl -s -o /dev/null -w '%{http_code}' "$BASE/Market/Listings/Details/$ID")" = "404" || { echo "HATA: 404 beklenirdi"; exit 1; }; echo "OK: silinen ilan 404"

echo "== SIFIRLA"
T=$(token /Admin/Dashboard/Database)
curl -fs -o /dev/null -c "$JAR" -b "$JAR" -X POST "$BASE/Admin/Dashboard/ResetDatabase" --data-urlencode "__RequestVerificationToken=$T"
rows > /dev/null; echo "satır sayısı: $(grep -o '"id":[0-9]*' /tmp/rows.json | wc -l)"; head -c 1500 /tmp/rows.json; echo
# Ekran görüntüleri (Chrome varsa): bir ilan ekleyip güncelle, sonra sayfaları çek
if command -v google-chrome > /dev/null; then
  T=$(token /Market/Listings/Create)
  LOC=$(curl -s -o /dev/null -w "%{redirect_url}" -c "$JAR" -b "$JAR" -X POST "$BASE/Market/Listings/Create" \
    --data-urlencode "__RequestVerificationToken=$T" --data-urlencode "Type=Sale" --data-urlencode "Title=Algoritmalar Ders Kitabı" \
    --data-urlencode "Description=Cormen, 3. baskı. Birkaç sayfada not var." --data-urlencode "Category=CourseMaterial" \
    --data-urlencode "Condition=İyi" --data-urlencode "CourseCode=YZM 2116" --data-urlencode "Price=250")
  ID=${LOC##*/}
  T=$(token "/Market/Listings/Edit/$ID")
  curl -fs -o /dev/null -c "$JAR" -b "$JAR" -X POST "$BASE/Market/Listings/Edit/$ID" \
    --data-urlencode "__RequestVerificationToken=$T" --data-urlencode "Id=$ID" --data-urlencode "Type=Sale" --data-urlencode "Title=Algoritmalar Ders Kitabı" \
    --data-urlencode "Description=Cormen, 3. baskı. Birkaç sayfada not var." --data-urlencode "Category=CourseMaterial" \
    --data-urlencode "Condition=Çok iyi" --data-urlencode "CourseCode=YZM 2116" --data-urlencode "Price=200"
  mkdir -p shots
  shot() { google-chrome --headless=new --no-sandbox --disable-gpu --hide-scrollbars --window-size=$3 --virtual-time-budget=4000 --screenshot="shots/$2.png" "$BASE$1" 2>/dev/null || true; }
  shot /Admin/Dashboard/Database db 1500,1100
  shot /Admin/Dashboard/Database db-yarim 950,1100
  shot "/Market/Listings/Details/$ID" detay 1300,1000
  shot "/Market/Listings/Edit/$ID" duzenle 1300,1100
  shot /Admin/Dashboard/Database db-mobil 420,1400
  ls -la shots
  for f in shots/db*.png; do echo "B64START $f"; base64 -w 3000 "$f"; echo "B64END"; done
fi
echo "TÜM ADIMLAR BAŞARILI"
