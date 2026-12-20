/** Bounded change batches for format-2 fields. No truncation: later batches retain all edits. */
export function externalFieldBatches(fields:readonly {id:string;maxLength:number}[],saved:Readonly<Record<string,string>>,draft:Readonly<Record<string,string>>):Record<string,string>[] {
 const result:Record<string,string>[]=[];let batch:Record<string,string>=Object.create(null),size=0,count=0;
 for(const field of fields){
  const value=draft[field.id];if(value===saved[field.id])continue;
  if(typeof value!=='string'||field.id.length<1||field.id.length>64||value.length>field.maxLength||value.length>4000||value.includes('\0'))throw new Error('Invalid external simulation field value');
  const length=field.id.length+value.length;
  if(count&&(size+length>8192||count>=50)){result.push(batch);batch=Object.create(null);size=0;count=0;}
  batch[field.id]=value;size+=length;count++;
 }
 if(count)result.push(batch);return result;
}
