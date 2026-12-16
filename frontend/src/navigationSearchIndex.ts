/** Normalize Arabic spellings while keeping the index limited to visible navigation. */
export function normalizeNavigationText(value:string){return value.normalize('NFKC').toLocaleLowerCase().replace(/[\u064b-\u065f\u0670\u0640]/g,'').replace(/[أإآٱ]/g,'ا').replace(/ى/g,'ي').replace(/ة/g,'ه').replace(/\s+/g,' ').trim();}
export function filterNavigationItems<T extends {label:string;group:string}>(items:T[],query:string):T[]{
 const words=normalizeNavigationText(query).split(' ').filter(Boolean);
 if(!words.length)return items;
 return items.filter(item=>{const text=normalizeNavigationText(item.label+' '+item.group);return words.every(word=>text.includes(word));});
}
