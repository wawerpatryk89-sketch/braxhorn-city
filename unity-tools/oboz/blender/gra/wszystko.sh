#!/bin/bash
cd /home/claude/blend; L=${@:-"sauna laznia oktagon arena_lesna tablica arena_glowna stanowiska stolowka budynki wiaty silownia brama kadra bieznia domek"}
echo $L | tr ' ' '\n' | xargs -P 2 -I{} sh -c 'timeout 900 python3 -W ignore gra/eksport.py {} > gra/wyn/{}.log 2>&1; grep -a "GOTOWE\|Error" gra/wyn/{}.log | cut -c1-330 >> gra/wyn/postep.txt'
echo KONIEC >> gra/wyn/postep.txt
