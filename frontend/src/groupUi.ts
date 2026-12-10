/** Empty optional integers must be omitted: ASP.NET rejects ?year= before endpoint execution. */
export function studentPickerPath(search='',program='',year=''):string {
 const query=new URLSearchParams();
 if(search.trim())query.set('search',search.trim());
 if(program==='Bachelor'||program==='Diploma')query.set('program',program);
 if(['1','2','3','4'].includes(year))query.set('year',year);
 return '/student-groups/students'+(query.size?'?'+query.toString():'');
}
