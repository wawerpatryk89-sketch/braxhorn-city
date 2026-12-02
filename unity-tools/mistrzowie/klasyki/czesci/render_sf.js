// node render_sf.js <three dir> <out.jpg> <glb> <yawDeg> [json opts]
// opts: {hide:"regex", open:true (Polonez rig: doors/hood/trunk open, front wheels steered), el:.32, dist:1.0, fov:30, label:""}
const { chromium } = require('playwright');
const fs = require('fs'); const path = require('path');
const [threeDir, out, glb, yawS, optS] = process.argv.slice(2);
const opts = optS ? JSON.parse(optS) : {};
const html = `<!doctype html><html><body style="margin:0;background:#e9e9ea">
<script type="importmap">{"imports":{"three":"http://p.local/three/build/three.module.js","three/addons/":"http://p.local/three/examples/jsm/"}}</script>
<script type="module">
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
const W=1600,H=960;
const r=new THREE.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});r.setSize(W,H);document.body.appendChild(r.domElement);
r.toneMapping=THREE.ACESFilmicToneMapping;r.toneMappingExposure=1.0;r.outputColorSpace=THREE.SRGBColorSpace;
const s=new THREE.Scene();s.background=new THREE.Color(0xe6e7e9);
const pm=new THREE.PMREMGenerator(r);s.environment=pm.fromScene(new RoomEnvironment(),.04).texture;
const sun=new THREE.DirectionalLight(0xffffff,1.5);sun.position.set(3,6,4);s.add(sun);
const fl=new THREE.Mesh(new THREE.PlaneGeometry(2000,2000),new THREE.MeshStandardMaterial({color:0xf0f0ee,roughness:.7}));fl.rotation.x=-Math.PI/2;s.add(fl);
window.go=async(o,yaws)=>{
  const g=await new GLTFLoader().loadAsync('http://p.local/model.glb');
  if(o.hide){const re=new RegExp(o.hide);const kill=[];g.scene.traverse(x=>{if(re.test(x.name))kill.push(x);});kill.forEach(x=>x.parent&&x.parent.remove(x));}
  if(o.opaque){g.scene.traverse(x=>{if(x.isMesh){const ms=Array.isArray(x.material)?x.material:[x.material];ms.forEach(m=>{m.transparent=false;m.depthWrite=true;m.alphaTest=0;m.opacity=1;m.side=THREE.DoubleSide;m.needsUpdate=true;});}});}
  if(o.clay){const cm=new THREE.MeshStandardMaterial({color:0xb8bcc4,metalness:.6,roughness:.18,side:THREE.DoubleSide});g.scene.traverse(x=>{if(x.isMesh){x.material=cm;}});}
  if(o.glass){g.scene.traverse(x=>{if(x.isMesh){const ms=Array.isArray(x.material)?x.material:[x.material];ms.forEach(m=>{if('transmission' in m)m.transmission=0;m.transparent=true;m.depthWrite=true;m.side=THREE.DoubleSide;m.needsUpdate=true;});}});}
  g.scene.updateMatrixWorld(true);
  let box=new THREE.Box3().setFromObject(g.scene);let size=box.getSize(new THREE.Vector3());let c=box.getCenter(new THREE.Vector3());
  if(!o.orto)g.scene.position.sub(new THREE.Vector3(c.x,box.min.y,c.z));s.add(g.scene);g.scene.updateMatrixWorld(true);
  const found=[];
  if(o.open){
    const up=new THREE.Vector3(0,1,0);
    const rot=(re,ax,ang)=>{g.scene.traverse(x=>{if(re.test(x.name)&&!found.includes(x.name)){found.push(x.name);
      const q=new THREE.Quaternion().setFromAxisAngle(ax,ang);
      // rotate about the node's own origin in world space
      const pw=new THREE.Vector3();x.getWorldPosition(pw);
      const parentInv=new THREE.Matrix4().copy(x.parent.matrixWorld).invert();
      const wq=new THREE.Quaternion();x.getWorldQuaternion(wq);wq.premultiply(q);
      const pq=new THREE.Quaternion();x.parent.getWorldQuaternion(pq);x.quaternion.copy(pq.invert().multiply(wq));x.updateMatrixWorld(true);}});};
    for(const [re,ang] of o.open){
      const R=new RegExp(re.r);const ax=new THREE.Vector3(...re.ax);rot(R,ax,ang*Math.PI/180);}
  }
  const L=Math.max(size.x,size.z), Hh=size.y;
  const cam=new THREE.PerspectiveCamera(o.fov||30,W/H,Math.max(L,Hh)*.005,Math.max(L,Hh)*20);
  if(o.orto){const [u0,u1,v0,v1]=o.orto;const asp=W/H;let w=u1-u0,h=v1-v0;if(w/h>asp)h=w/asp;else w=h*asp;
    const cu=(u0+u1)/2,cv=(v0+v1)/2;const oc=new THREE.OrthographicCamera(-w/2,w/2,h/2,-h/2,.1,100);
    oc.position.set(o.ortoX??20,cv,-cu);oc.up.set(0,1,0);oc.lookAt(0,cv,-cu);fl.visible=false;s.background=new THREE.Color(0xffffff);
    r.render(s,oc);return {size:[size.x,size.y,size.z],found,imgs:[r.domElement.toDataURL('image/png')],orto:[cu-w/2,cu+w/2,cv-h/2,cv+h/2]};}
  if(o.solo){const names=[];g.scene.traverse(x=>{if(x.isMesh){const nm=/^p[0-9]+/.test(x.name)?x.name:x.parent.name;if(/^p[0-9]+/.test(nm)&&!names.includes(nm))names.push(nm);}});
    const red=new THREE.MeshStandardMaterial({color:0xe02020,roughness:.5,side:THREE.DoubleSide}),gr=new THREE.MeshStandardMaterial({color:0xd8d8d8,roughness:.8,side:THREE.DoubleSide});
    const imgs=[],labs=[];for(const n of names){g.scene.traverse(x=>{if(x.isMesh)x.material=(x.name===n||x.parent.name===n)?red:gr;});
      for(const yaw of yaws){const a=yaw*Math.PI/180;const d=Math.max(L,Hh*1.6)*(o.dist||1.55);
        cam.position.set(Math.sin(a)*d,Hh*.5+d*(o.el??.30),Math.cos(a)*d);cam.lookAt(0,Hh*.42,0);r.render(s,cam);imgs.push(r.domElement.toDataURL('image/jpeg',.8));labs.push(n+'_'+yaw);}}
    return {size:[size.x,size.y,size.z],found,imgs,labs};}
  const imgs=[];for(const yaw of yaws){const a=yaw*Math.PI/180;const d=Math.max(L,Hh*1.6)*(o.dist||1.55);
  cam.position.set(Math.sin(a)*d,Hh*.5+d*(o.el??.30),Math.cos(a)*d);cam.lookAt(0,Hh*.42,0);r.render(s,cam);imgs.push(r.domElement.toDataURL('image/jpeg',.92));}
  return {size:[size.x,size.y,size.z],found,imgs};
};
window.ready=true;
</script></body></html>`;
(async () => {
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--disable-dev-shm-usage', '--js-flags=--max-old-space-size=6000'] });
  const p = await b.newPage({ viewport: { width: 1600, height: 960 } });
  p.on('console', m => { if (m.type() === 'error') console.log('page:', m.text()); });
  await p.route('http://p.local/**', route => {
    const u = new URL(route.request().url()); let f;
    if (u.pathname === '/') return route.fulfill({ contentType: 'text/html', body: html });
    if (u.pathname === '/model.glb') f = glb; else if (u.pathname.startsWith('/three/')) f = path.join(threeDir, u.pathname.slice(7)); else return route.fulfill({ status: 404, body: '' });
    if (!fs.existsSync(f)) return route.fulfill({ status: 404, body: '' });
    route.fulfill({ body: fs.readFileSync(f), contentType: f.endsWith('.js') ? 'application/javascript' : 'application/octet-stream' });
  });
  await p.goto('http://p.local/'); await p.waitForFunction('window.ready===true', null, { timeout: 60000 });
  const yaws = yawS.split(',').map(Number);
  const res = await p.evaluate(([o, y]) => window.go(o, y), [opts, yaws]);
  res.imgs.forEach((im, i) => fs.writeFileSync(out.replace('.jpg', '_' + (res.labs ? res.labs[i] : yaws[i]) + '.jpg'), Buffer.from(im.split(',')[1], 'base64')));
  console.log('size', res.size.map(x => x.toFixed(3)).join(' x '), 'found', JSON.stringify(res.found), res.orto?('orto '+JSON.stringify(res.orto)):'');
  await b.close();
})();
