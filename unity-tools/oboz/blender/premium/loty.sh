cd /home/claude/blend
for w in lot_tor lot_domki; do timeout 900 python3 -W ignore premium/przeglad.py 1400 16 $w > prz_$w.log 2>&1; done; echo KONIEC > loty.log
