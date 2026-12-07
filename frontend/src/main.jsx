// Application entry point: router and authenticated session.
import { Auth, Notice, Guard } from "./common.jsx";
import { Shell } from "./layout.jsx";
import { Home, Catalog, Details, Favorites, Cart, Teachers, About, Faq } from "./pages/Catalog.jsx";
import { AuthPage, Profile, RecoveryPage } from "./pages/Account.jsx";
import { MyLearning, Learn, Quiz, Certificate, Verify, Payments } from "./pages/Learning.jsx";
import { Instructor, CourseEditor, InstructorDashboard, InstructorStudents, Revenue } from "./pages/Instructor.jsx";
import { Admin } from "./pages/Admin.jsx";
import React, { useState, useEffect } from "react";
import { createRoot } from "react-dom/client";
import { HashRouter, Routes, Route, Link } from "react-router-dom";
import { api } from "./api.js";
import './style.css';
// Define app and handle its main operations.
function App() {
    // Keep user, s in React state.
    const [user, S] = useState(null), [authError, E] = useState('');
    // Load data from the backend API.
    const refresh = async () => {
        // Handle errors from the operations in this block.
        try {
            S(await api('/auth/me'));
            E('');
        }
        catch (e) {
            S({ authenticated: false });
            E(e.message);
        }
    };
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        refresh();
    }, []);
    // Render the interface for this component.
    return <Auth.Provider value={{ user, refresh }}>
        <HashRouter>
            <Shell>
                {authError && <Notice message={`Backend: ${authError}`} />}
                <Routes>
                    <Route path="/" element={<Home />} />
                    <Route path="/courses" element={<Catalog />} />
                    <Route path="/instructors" element={<Teachers />} />
                    <Route path="/about" element={<About />} />
                    <Route path="/faq" element={<Faq />} />
                    <Route path="/favorites" element={<Favorites />} />
                    <Route path="/cart" element={<Cart />} />
                    <Route path="/profile" element={<Profile />} />
                    <Route
                        path="/instructor/students"
                        element={<Guard role="Instructor">
                            <InstructorStudents />
                        </Guard>} />
                    <Route path="/instructor/revenue" element={<Guard role="Instructor">
                        <Revenue />
                    </Guard>} />
                    <Route path="/instructor/courses" element={<Guard role="Instructor">
                        <Instructor />
                    </Guard>} />
                    <Route
                        path="/instructor/dashboard"
                        element={<Guard role="Instructor">
                            <InstructorDashboard />
                        </Guard>} />
                    <Route path="/course/:id" element={<Details />} />
                    <Route path="/login" element={<AuthPage />} />
                    <Route path="/register" element={<AuthPage register />} />
                    <Route path="/forgot-password" element={<RecoveryPage />} />
                    <Route path="/reset-password" element={<RecoveryPage reset />} />
                    <Route path="/learning" element={<Guard role="Student">
                        <MyLearning />
                    </Guard>} />
                    <Route path="/learn/:id" element={<Guard role="Student">
                        <Learn />
                    </Guard>} />
                    <Route path="/quiz/:id" element={<Guard role="Student">
                        <Quiz />
                    </Guard>} />
                    <Route path="/payments" element={<Guard role="Student">
                        <Payments />
                    </Guard>} />
                    <Route path="/instructor" element={<Guard role="Instructor">
                        <Instructor />
                    </Guard>} />
                    <Route path="/instructor/new" element={<Guard role="Instructor">
                        <CourseEditor />
                    </Guard>} />
                    <Route path="/instructor/edit/:id" element={<Guard role="Instructor">
                        <CourseEditor />
                    </Guard>} />
                    <Route path="/admin" element={<Guard role="Admin">
                        <Admin />
                    </Guard>} />
                    <Route path="/certificate/:code" element={<Certificate />} />
                    <Route path="/verify" element={<Verify />} />
                    <Route
                        path="*"
                        element={<div className="empty">
                            <h1 className="error-code">404</h1>
                            <h2>الصفحة غير موجودة</h2>
                            <Link to="/">العودة للرئيسية</Link>
                        </div>} />
                </Routes>
            </Shell>
        </HashRouter>
    </Auth.Provider>;
}
// Mount the React application in the page.
createRoot(document.getElementById("root")).render(<App />);
