import type { APIRoute } from 'astro';
import contract from '../../content-data/identity.v1.json?raw';

export const GET: APIRoute = () =>
  new Response(contract, { headers: { 'Content-Type': 'application/json; charset=utf-8' } });
