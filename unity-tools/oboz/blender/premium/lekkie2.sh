cd /home/claude/blend
# przebudowa wszystkich miejsc z nowym drewnem, potem wersje lekkie
for c in ${@}; do
  case $c in
    oktagon|arena_lesna|tablica|sauna) timeout 500 python3 -W ignore premium/$c.py po 400 1 "" ;;
    laznia) timeout 500 python3 -W ignore premium/laznia.py po 200 1 zewn ;;
    arena_glowna) timeout 500 python3 -W ignore premium/$c.py po 200 1 zewn ;;
    *) timeout 500 python3 -W ignore premium/$c.py 400 1 "" ;;
  esac > bud_$c.log 2>&1
  timeout 400 python3 -W ignore premium/odchudz.py premium_$c 2>&1 | grep -a "SKLEJONE\|rror"; cp lekkie/premium_$c.blend lekkie_pelne/
  [ $c = bieznia ] || timeout 400 python3 -W ignore premium/zlotu.py premium_$c 2>&1 | grep -a "ZLOTU\|rror"
done; echo KONIEC
