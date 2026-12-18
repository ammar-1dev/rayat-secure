import {useState} from 'react';
import {useAuth,useData} from './ui';

/** The selected approved image replaces the account initial in the avatar only. */
export function ProfileAvatar() {
 const {user}=useAuth(), backgrounds=useData(user?.backgroundId?'/backgrounds':null);
 const [failed,setFailed]=useState('');
 const selected=backgrounds.data?.find((b:any)=>b.active&&b.id===user?.backgroundId);
 const selectedUrl=selected?.url as string|undefined;
 const avatarUrl=user?.avatarAssetId?'/api/assets/'+user.avatarAssetId+'/content':undefined;
 const src=selectedUrl&&selectedUrl!==failed?selectedUrl:avatarUrl&&avatarUrl!==failed?avatarUrl:undefined;
 return <span className="avatar">{src?<img key={src} src={src} alt="" onError={()=>setFailed(src)}/>:user?.fullName?.slice(0,1)}</span>;
}
