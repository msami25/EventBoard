import { useEffect, useState } from 'react';
import { toast } from 'react-hot-toast';
import useAxiosPrivate from '../../hooks/useAxiosPrivate';
import { axiosPublic } from '../../services/api';
import ConfirmDialog from '../../components/ConfirmDialog';
import styles from './AdminDashboard.module.css';

const AdminCategories = () => {
    const [categories, setCategories] = useState([]);
    const [newCategory, setNewCategory] = useState('');
    const [deleteDialog, setDeleteDialog] = useState({ isOpen: false, categoryId: null });
    const [loading, setLoading] = useState(true);
    const axiosPrivate = useAxiosPrivate();

    useEffect(() => {
        fetchCategories();
    }, []);

    const fetchCategories = async () => {
        try {
            const res = await axiosPublic.get('/Categories');
            setCategories(res.data);
        } catch {
            console.error('Failed to load categories');
        } finally {
            setLoading(false);
        }
    };

    const handleCreate = async (e) => {
        e.preventDefault();
        if (!newCategory.trim()) return;
        try {
            await axiosPrivate.post('/Categories', { name: newCategory });
            setNewCategory('');
            fetchCategories();
            toast.success('Category created');
        } catch {
            toast.error('Failed to create category');
        }
    };

    const handleDelete = (id) => {
        setDeleteDialog({ isOpen: true, categoryId: id });
    };

    const confirmDelete = async () => {
        if (!deleteDialog.categoryId) return;
        try {
            await axiosPrivate.delete(`/Categories/${deleteDialog.categoryId}`);
            fetchCategories();
            toast.success('Category deleted');
            setDeleteDialog({ isOpen: false, categoryId: null });
        } catch {
            toast.error('Failed to delete category');
            setDeleteDialog({ isOpen: false, categoryId: null });
        }
    };

    if (loading) return <div style={{ padding: '2rem' }}>Loading...</div>;

    return (
        <div className={styles.dashboardContainer}>
            <div className={styles.pageHeader}>
                <h2 className={styles.pageTitle}>Manage Categories</h2>
            </div>
            
            <div className={styles.glassCard} style={{ marginBottom: '2.5rem', maxWidth: '600px' }}>
                <h5 style={{ marginBottom: '1rem', color: '#111827', fontWeight: '600', fontSize: '1rem' }}>Add New Category</h5>
                <form onSubmit={handleCreate} style={{ display: 'flex', gap: '1rem' }}>
                    <input 
                        type="text" 
                        className="form-control form-control-sm" 
                        placeholder="e.g. Technology, Music, Sports" 
                        value={newCategory} 
                        onChange={e => setNewCategory(e.target.value)} 
                        style={{ borderRadius: '6px' }}
                    />
                    <button type="submit" className={styles.btnGradient}>Add Category</button>
                </form>
            </div>

            <div className={styles.tableContainer} style={{ maxWidth: '600px' }}>
                <table className={styles.customTable}>
                    <thead>
                        <tr>
                            <th>Category Name</th>
                            <th>ID</th>
                            <th style={{ width: '80px', textAlign: 'right' }}>Action</th>
                        </tr>
                    </thead>
                    <tbody>
                        {categories.map(cat => (
                            <tr key={cat.id}>
                                <td style={{ fontWeight: '500' }}>{cat.name}</td>
                                <td style={{ color: '#6b7280', fontSize: '0.8rem' }}>{cat.id}</td>
                                <td style={{ textAlign: 'right' }}>
                                    <button 
                                        onClick={() => handleDelete(cat.id)} 
                                        className="btn btn-sm btn-outline-danger"
                                        style={{ borderRadius: '4px', padding: '0.15rem 0.4rem' }}
                                    >
                                        <i className="bi bi-trash"></i>
                                    </button>
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            
            <ConfirmDialog 
                isOpen={deleteDialog.isOpen}
                title="Delete Category"
                message="Are you sure you want to delete this category? This action cannot be undone."
                onConfirm={confirmDelete}
                onCancel={() => setDeleteDialog({ isOpen: false, categoryId: null })}
            />

            {categories.length === 0 && (
                <div style={{ textAlign: 'center', padding: '3rem', color: '#6b7280' }}>
                    <p>No categories found.</p>
                </div>
            )}
        </div>
    );
};
export default AdminCategories;
