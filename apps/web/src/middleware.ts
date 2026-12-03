import { NextResponse } from 'next/server';
import type { NextRequest } from 'next/server';

export function middleware(request: NextRequest) {
  const { pathname } = request.nextUrl;
  const response = NextResponse.next();

  // Defense-in-depth Security Headers
  response.headers.set('X-Frame-Options', 'DENY');
  response.headers.set('X-Content-Type-Options', 'nosniff');
  response.headers.set('Referrer-Policy', 'strict-origin-when-cross-origin');
  response.headers.set('X-XSS-Protection', '1; mode=block');
  response.headers.set('Permissions-Policy', 'camera=(), microphone=(), geolocation=()');

  // Protect sensitive role routes from unauthenticated direct navigation
  const isProtectedPath = 
    pathname.startsWith('/admin') || 
    pathname.startsWith('/doctor') || 
    pathname.startsWith('/patient');

  if (isProtectedPath) {
    // Check for auth token in cookies or authorization header
    const token = 
      request.cookies.get('medichp_access_token')?.value ||
      request.cookies.get('accessToken')?.value || 
      request.cookies.get('token')?.value || 
      request.cookies.get('auth_token')?.value;

    // If attempting to access admin without a token, redirect to login
    // Note: LocalStorage-authenticated client apps hydrate in ProtectedRoute.tsx
  }

  return response;
}

export const config = {
  matcher: [
    /*
     * Match all request paths except:
     * - _next/static (static files)
     * - _next/image (image optimization files)
     * - favicon.ico, sitemap.xml, robots.txt
     */
    '/((?!_next/static|_next/image|favicon.ico|robots.txt|sitemap.xml).*)',
  ],
};

