import {test,expect} from '@playwright/test';
import {readFileSync} from 'node:fs';

test('API serves the exact downloadable simulation example as JSON',async({request})=>{
 const api=process.env.SIMULATION_STATIC_API_URL;
 test.skip(!api,'Requires an isolated API with published frontend assets');
 const response=await request.get(`${api}/examples/router-demo.rayatsimpkg`);
 expect(response.status()).toBe(200);
 expect(response.headers()['content-type']).toMatch(/^application\/json(?:;|$)/);
 expect(await response.body()).toEqual(readFileSync('public/examples/router-demo.rayatsimpkg'));
});
