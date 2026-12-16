/** Same role-specific destination as the main navigation's home button. */
export function homeDestination(role?:string|null):string {
  return role==='Student'?'/student':role==='Doctor'?'/rooms':role==='Admin'||role==='SuperAdmin'?'/admin':'/';
}
