import {contrastRatio,READER_DARK_SURFACE,READER_LIGHT_SURFACE} from './readableColors.ts';
/* Theme adaptation preserves hue/saturation rather than washing the saved brand out with white. */
export function vividBrandAccent(input:string,light:boolean){
 const hex=/^#[a-f\d]{6}$/i.test(input)?input:'#147d75';
 const [r,g,b]=[1,3,5].map(i=>parseInt(hex.slice(i,i+2),16)/255),max=Math.max(r,g,b),min=Math.min(r,g,b),delta=max-min,l=(max+min)/2;
 const saturation=delta===0?0:delta/(1-Math.abs(2*l-1));
 let hue=delta===0?0:max===r?((g-b)/delta)%6:max===g?(b-r)/delta+2:(r-g)/delta+4;hue=(hue*60+360)%360;
 const convert=(value:number)=>{const c=(1-Math.abs(2*value-1))*saturation,x=c*(1-Math.abs((hue/60)%2-1)),m=value-c/2;const tuple=hue<60?[c,x,0]:hue<120?[x,c,0]:hue<180?[0,c,x]:hue<240?[0,x,c]:hue<300?[x,0,c]:[c,0,x];return '#'+tuple.map(v=>Math.round((v+m)*255).toString(16).padStart(2,'0')).join('')};
 const background=light?READER_LIGHT_SURFACE:READER_DARK_SURFACE,required=light?5:4.6;
 if(contrastRatio(hex,background)>=required)return hex;
 for(let step=1;step<=100;step++){const target=light?Math.max(0,l-step/100):Math.min(1,l+step/100),value=convert(target);if(contrastRatio(value,background)>=required)return value}
 return light?'#000000':'#ffffff';
}
