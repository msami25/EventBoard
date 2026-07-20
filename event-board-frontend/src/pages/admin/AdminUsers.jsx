import { useCallback, useEffect, useState } from 'react';
import { toast } from 'react-hot-toast';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import ConfirmDialog from '../../components/ConfirmDialog';
import styles from './AdminDashboard.module.css';

const EMPTY_DIALOG = { isOpen: false, action: null, user: null };

const AdminUsers = () => {
    const [users, setUsers] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');
    const [pendingUserId, setPendingUserId] = useState(null);
    const [dialog, setDialog] = useState(EMPTY_DIALOG);
    const axiosPrivate = useAxiosPrivate();

    const fetchUsers = useCallback(async () => {
        setLoading(true);
        setError('');
        try {
            const response = await axiosPrivate.get('/admin/users');
            setUsers(Array.isArray(response.data) ? response.data : []);
        } catch (requestError) {
            console.error(requestError);
            setError('Could not load users. Please try again.');
        } finally {
            setLoading(false);
        }
    }, [axiosPrivate]);

    useEffect(() => {
        fetchUsers();
    }, [fetchUsers]);

    const updateRow = (updatedUser) => {
        setUsers((currentUsers) => currentUsers.map((user) =>
            user.id === updatedUser.id ? updatedUser : user));
    };

    const getApiError = (requestError) =>
        requestError.response?.data?.message || 'The user could not be updated.';

    const updateRole = async (user, role) => {
        setPendingUserId(user.id);
        try {
            const response = await axiosPrivate.patch(`/admin/users/${user.id}/role`, { role });
            updateRow(response.data);
            toast.success(`${user.userName} is now ${role}.`);
        } catch (requestError) {
            toast.error(getApiError(requestError));
        } finally {
            setPendingUserId(null);
        }
    };

    const updateStatus = async (user, isDisabled) => {
        setPendingUserId(user.id);
        try {
            const response = await axiosPrivate.patch(
                `/admin/users/${user.id}/status`,
                { isDisabled });
            updateRow(response.data);
            toast.success(`${user.userName} has been ${isDisabled ? 'disabled' : 'enabled'}.`);
        } catch (requestError) {
            toast.error(getApiError(requestError));
        } finally {
            setPendingUserId(null);
        }
    };

    const requestDisruptiveAction = (action, user) => {
        setDialog({ isOpen: true, action, user });
    };

    const confirmAction = async () => {
        const { action, user } = dialog;
        if (!user) return;

        if (action === 'demote') {
            await updateRole(user, 'User');
        } else if (action === 'disable') {
            await updateStatus(user, true);
        }
        setDialog(EMPTY_DIALOG);
    };

    if (loading) return <div className={styles.stateMessage}>Loading users...</div>;

    if (error) {
        return (
            <div className={styles.stateMessage} role="alert">
                <p>{error}</p>
                <button type="button" className={styles.btnGradient} onClick={fetchUsers}>Retry</button>
            </div>
        );
    }

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <h2 className={styles.pageTitle}>User Management</h2>
            </div>

            <div className={styles.tableContainer}>
                <table className={styles.customTable}>
                    <thead>
                        <tr>
                            <th>Username</th>
                            <th>Email Address</th>
                            <th>Role</th>
                            <th>Status</th>
                            <th>Actions</th>
                        </tr>
                    </thead>
                    <tbody>
                        {users.map((user) => {
                            const actionsDisabled = pendingUserId !== null;
                            return (
                                <tr key={user.id}>
                                    <td style={{ fontWeight: '500' }}>{user.userName}</td>
                                    <td>{user.email}</td>
                                    <td>
                                        <span className={user.role === 'Admin' ? styles.badgePrimary : styles.badgeSecondary}>
                                            {user.role}
                                        </span>
                                    </td>
                                    <td>
                                        <span className={user.isDisabled ? styles.badgeDanger : styles.badgeSuccess}>
                                            {user.isDisabled ? 'Disabled' : 'Enabled'}
                                        </span>
                                    </td>
                                    <td>
                                        <div className={styles.actionGroup}>
                                            {user.role === 'User' ? (
                                                <button
                                                    type="button"
                                                    className="btn btn-sm btn-outline-primary"
                                                    disabled={actionsDisabled}
                                                    onClick={() => updateRole(user, 'Admin')}
                                                >
                                                    Promote
                                                </button>
                                            ) : (
                                                <button
                                                    type="button"
                                                    className="btn btn-sm btn-outline-warning"
                                                    disabled={actionsDisabled}
                                                    onClick={() => requestDisruptiveAction('demote', user)}
                                                >
                                                    Demote
                                                </button>
                                            )}
                                            {user.isDisabled ? (
                                                <button
                                                    type="button"
                                                    className="btn btn-sm btn-outline-success"
                                                    disabled={actionsDisabled}
                                                    onClick={() => updateStatus(user, false)}
                                                >
                                                    Enable
                                                </button>
                                            ) : (
                                                <button
                                                    type="button"
                                                    className="btn btn-sm btn-outline-danger"
                                                    disabled={actionsDisabled}
                                                    onClick={() => requestDisruptiveAction('disable', user)}
                                                >
                                                    Disable
                                                </button>
                                            )}
                                        </div>
                                    </td>
                                </tr>
                            );
                        })}
                        {users.length === 0 && (
                            <tr>
                                <td colSpan="5" className={styles.emptyCell}>No users found.</td>
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>

            <ConfirmDialog
                isOpen={dialog.isOpen}
                title={dialog.action === 'demote' ? 'Demote administrator' : 'Disable account'}
                message={dialog.action === 'demote'
                    ? `Demote ${dialog.user?.userName} to User? Their current admin authorization will be invalidated.`
                    : `Disable ${dialog.user?.userName}? Their active authentication will be invalidated.`}
                confirmText={dialog.action === 'demote' ? 'Demote' : 'Disable'}
                isBusy={pendingUserId === dialog.user?.id}
                onConfirm={confirmAction}
                onCancel={() => setDialog(EMPTY_DIALOG)}
            />
        </div>
    );
};

export default AdminUsers;
