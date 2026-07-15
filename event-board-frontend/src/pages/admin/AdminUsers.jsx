import { useEffect, useState } from 'react';
import { toast } from 'react-hot-toast';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import ConfirmDialog from '../../components/ConfirmDialog';
import styles from './AdminDashboard.module.css';

const AdminUsers = () => {
    const [users, setUsers] = useState([]);
    const [loading, setLoading] = useState(true);
    const [deleteDialog, setDeleteDialog] = useState({ isOpen: false, userId: null });
    const axiosPrivate = useAxiosPrivate();

    useEffect(() => {
        fetchUsers();
    }, [axiosPrivate]);

    const fetchUsers = async () => {
        try {
            const res = await axiosPrivate.get('/Users');
            setUsers(res.data);
        } catch (err) {
            console.error(err);
        } finally {
            setLoading(false);
        }
    };

    const handleDelete = (id) => {
        setDeleteDialog({ isOpen: true, userId: id });
    };

    const confirmDelete = async () => {
        if (!deleteDialog.userId) return;
        try {
            await axiosPrivate.delete(`/Users/${deleteDialog.userId}`);
            fetchUsers();
            toast.success('User deleted successfully');
            setDeleteDialog({ isOpen: false, userId: null });
        } catch (err) {
            toast.error('Failed to delete user');
            setDeleteDialog({ isOpen: false, userId: null });
        }
    };

    if (loading) return <div style={{ padding: '2rem' }}>Loading users...</div>;

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <h2 className={styles.pageTitle}>Manage Users</h2>
            </div>
            
            <div className={styles.tableContainer}>
                <table className={styles.customTable}>
                    <thead>
                        <tr>
                            <th>User ID</th>
                            <th>Username</th>
                            <th>Email Address</th>
                            <th>Role</th>
                            <th style={{ textAlign: 'right' }}>Action</th>
                        </tr>
                    </thead>
                    <tbody>
                        {users.map(u => (
                            <tr key={u.id}>
                                <td style={{ color: '#6b7280', fontSize: '0.8rem' }}>{u.id}</td>
                                <td style={{ fontWeight: '500' }}>
                                    <div style={{ display: 'flex', alignItems: 'center' }}>
                                        <div style={{ 
                                            width: '28px', height: '28px', borderRadius: '50%', 
                                            background: '#f3f4f6', display: 'flex', alignItems: 'center', 
                                            justifyContent: 'center', marginRight: '0.75rem', color: '#4b5563',
                                            border: '1px solid #e5e7eb'
                                        }}>
                                            <i className="bi bi-person"></i>
                                        </div>
                                        {u.userName}
                                    </div>
                                </td>
                                <td>{u.email}</td>
                                <td>
                                    <span className={u.role === 'Admin' ? styles.badgePrimary : styles.badgeSecondary}>
                                        {u.role}
                                    </span>
                                </td>
                                <td style={{ textAlign: 'right' }}>
                                    <button 
                                        className="btn btn-sm btn-outline-danger"
                                        onClick={() => handleDelete(u.id)}
                                        disabled={u.role === 'Admin'}
                                        style={{ borderRadius: '4px', fontSize: '0.75rem', padding: '0.2rem 0.5rem' }}
                                    >
                                        Delete
                                    </button>
                                </td>
                            </tr>
                        ))}
                        {users.length === 0 && (
                            <tr><td colSpan="5" style={{ textAlign: 'center', color: '#6b7280', padding: '3rem' }}>No users found.</td></tr>
                        )}
                    </tbody>
                </table>
            </div>

            <ConfirmDialog 
                isOpen={deleteDialog.isOpen}
                title="Delete User"
                message="Are you sure you want to delete this user? This action cannot be undone."
                onConfirm={confirmDelete}
                onCancel={() => setDeleteDialog({ isOpen: false, userId: null })}
            />
        </div>
    );
};
export default AdminUsers;
