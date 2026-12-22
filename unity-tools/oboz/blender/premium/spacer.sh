cd /home/claude/blend
S=$1; SPP=$2; T=$3; shift 3
for w in $@; do
  r=$(timeout 700 python3 -W ignore premium/podloze.py $w $S $SPP $T 2>&1 | grep -a "KADR\|Error"); case "$r" in *KADR*) echo "$r";; *) LEKKO=1 timeout 700 python3 -W ignore premium/podloze.py $w $S $SPP $T 2>&1 | grep -a "KADR\|Error" || echo "BRAK $w";; esac
done; echo KONIEC
