const fs=require('fs'),p='outputs/JPEGメタデータ編集.html';let h=fs.readFileSync(p,'utf8');
const a='container.removeAttributeNS(NS.rdf,\'parseType\');container.replaceChildren(description);';
const b="let owner=container.parentElement;while(owner&&!(owner.namespaceURI===NS.rdf&&owner.localName==='Description'))owner=owner.parentElement;if(owner){owner.setAttributeNS('http://www.w3.org/2000/xmlns/','xmlns:measurement',NS.measurement);owner.setAttributeNS('http://www.w3.org/2000/xmlns/','xmlns:item',NS.item);}container.removeAttributeNS(NS.rdf,'parseType');container.replaceChildren(description);";
if(!h.includes(a))throw Error('fix missing');h=h.replace(a,()=>b);fs.writeFileSync(p,h);
