import json,zdalny
z=zdalny.otworz()
json.dump([(i.filename,i.file_size,i.compress_size) for i in z.infolist()],open('lista.json','w'))
print('zapisano lista.json')
