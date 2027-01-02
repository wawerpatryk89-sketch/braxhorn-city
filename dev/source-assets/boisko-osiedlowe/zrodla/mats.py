"""Jedna tabela materialow: ten sam zapis buduje wezly w Blenderze i materialy w GLB."""
def lin(h):
    c=[int(h[i:i+2],16)/255 for i in(0,2,4)]; return [round(x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4,5) for x in c]
W=[1,1,1]
# nazwa: (zestaw kolor, zestaw normal/ORM, mnoznik koloru liniowy, mnoznik chropowatosci, sila normalnej, tryb, krycie, dwustronny)
M={
'BO_TrawaA':('Trawa','Trawa',[.80,.84,.80],1,1,None,1,0),'BO_TrawaB':('Trawa','Trawa',W,1,1,None,1,0),'BO_Linia':('Linia','Trawa',W,1,1,None,1,0),
'BO_Kostka':('Kostka','Kostka',W,1,1,None,1,0),'BO_StrefaGosp':('Kostka','Kostka',[.52,.74,.38],1,1,None,1,0),'BO_StrefaGosc':('Kostka','Kostka',[.55,.70,.92],1,1,None,1,0),
'BO_Kraweznik':('Beton','Beton',W,1,1,None,1,0),'BO_Beton':('Beton','Beton',[.80,.80,.78],1,1,None,1,0),'BO_Dach':('Beton','Beton',[.13,.14,.15],1,1,None,1,0),
'BO_TynkGrafit':('Tynk','Tynk',lin('4a4f52'),1,1,None,1,0),'BO_TynkJasny':('Tynk','Tynk',[.90,.89,.86],1,.7,None,1,0),
'BO_Drewno':('Drewno','Drewno',W,1,1,None,1,0),'BO_DrewnoDaleko':('Drewno','Drewno',[.47,.47,.48],1,.4,None,1,0),'BO_Posadzka':('Posadzka','Posadzka',W,1,1,None,1,0),'BO_Plytka':('Plytka','Plytka',W,1,1,None,1,0),
'BO_StalOcynk':('Ocynk','Ocynk',W,1,1,None,1,0),
'BO_StalCiemna':('Lakier','Lakier',lin('2f3436'),1,1,None,1,0),'BO_BialyLakier':('Lakier','Lakier',lin('f2f3f0'),.75,1,None,1,0),'BO_ZielenMarki':('Lakier','Lakier',lin('55833c'),.95,1,None,1,0),
'BO_SiedziskoCiemne':('Lakier','Lakier',lin('2a2e30'),1,1,None,1,0),'BO_Skaj':('Lakier','Lakier',lin('37505a'),.85,1,None,1,0),'BO_Sufit':('Lakier','Lakier',lin('e9e8e2'),1,.5,None,1,0),'BO_Ceramika':('Lakier','Lakier',lin('f4f5f3'),.28,.3,None,1,0),
'BO_Szklo':('Przezrocza','Przezrocza',lin('9db6b8'),.22,0,'BLEND',.42,0),'BO_Poliweglan':('Przezrocza','Przezrocza',lin('e2eeee'),.45,0,'BLEND',.48,1),
'BO_Siatka':('Siatka',None,W,.8,0,'BLEND',1,1),'BO_Panel':('Panel',None,W,.55,0,'BLEND',1,1),
'BO_Detale':('Detale','Detale',W,1,1,None,1,0),'BO_Dekale':('Dekale','Dekale',W,1,1,'BLEND',1,0),'BO_Deszcz':('Deszcz','Deszcz',W,1,0,'BLEND',1,0),
}
E={'BO_Emisja_Maszt':('fff4e2',4),'BO_Emisja_Wnetrze':('fff1dc',2.5),'BO_Emisja_Tablica':('ffb640',2.2)}
ALPHA={'Przezrocza','Siatka','Panel','Dekale','Deszcz'}; PLAIN={'Siatka','Panel'}
def files(s):
    b=f'BO_{s}_BaseColorAlpha_4K.png' if s in ALPHA else f'BO_{s}_BaseColor_4K.jpg'; return b,f'BO_{s}_Normal_4K.png',f'BO_{s}_ORM_4K.jpg'
