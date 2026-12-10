/* Presentation-only contrast correction. Never changes authored markup or saved data. */
// Conservative surfaces for R8: readable on both the canvas and the slightly tinted lesson surfaces.
export const READER_DARK_SURFACE='#213a55';
export const READER_LIGHT_SURFACE='#e7f0e7';
const channel=(v:number)=>{const s=v/255;return s<=0.04045?s/12.92:((s+0.055)/1.055)**2.4};
export function rgbHex(hex:string):number[]{return [1,3,5].map(i=>parseInt(hex.slice(i,i+2),16))}
export function luminance(hex:string){const [r,g,b]=rgbHex(hex).map(channel);return 0.2126*r+0.7152*g+0.0722*b}
export function contrastRatio(a:string,b:string){const l1=luminance(a),l2=luminance(b);return(Math.max(l1,l2)+0.05)/(Math.min(l1,l2)+0.05)}
export function readableColor(authored:string,background:string,target=4.5){
 if(!/^#[a-f\d]{6}$/i.test(authored)||!/^#[a-f\d]{6}$/i.test(background))return undefined;
 if(contrastRatio(authored,background)>=target)return authored;
 const destination=luminance(background)<0.2?255:0,parts=rgbHex(authored);
 for(let step=1;step<=100;step++){
  const amount=step/100,result='#'+parts.map(v=>Math.round(v+(destination-v)*amount).toString(16).padStart(2,'0')).join('');
  if(contrastRatio(result,background)>=target)return result;
 }
 return destination===255?'#ffffff':'#000000';
}
