import { Outlet } from 'react-router-dom';
import PublicNavbar from './PublicNavbar';

const PublicLayout = () => {
    return (
        <div style={{ display: 'flex', flexDirection: 'column', minHeight: '100vh', backgroundColor: '#f8fafc' }}>
            <PublicNavbar />
            <main style={{ flex: 1 }}>
                <Outlet />
            </main>
        </div>
    );
};

export default PublicLayout;
