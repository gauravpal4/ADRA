import { ThoughtStream } from './components/ThoughtStream';
import { useSignalR } from './hooks/useSignalR';
import { Activity, Wifi, WifiOff, Zap, Database, Shield, Brain, Moon, Sun } from 'lucide-react';
import { useState, useEffect } from 'react';
import './App.css';

const API_URL = 'http://localhost:5186';
const HUB_URL = `${API_URL}/hubs/thoughtstream`;

function App() {
  const { isConnected, thoughts, getRecentThoughts } = useSignalR(HUB_URL);
  const [theme, setTheme] = useState<'dark' | 'light'>(() => {
    const saved = localStorage.getItem('theme');
    return (saved as 'dark' | 'light') || 'dark';
  });

  useEffect(() => {
    localStorage.setItem('theme', theme);
    document.documentElement.setAttribute('data-theme', theme);
  }, [theme]);

  const toggleTheme = () => {
    setTheme(prev => prev === 'dark' ? 'light' : 'dark');
  };

  return (
    <div className="min-h-screen theme-bg p-6 transition-colors duration-300">
      {/* Background Effects */}
      <div className="fixed inset-0 overflow-hidden pointer-events-none">
        <div className="absolute top-0 -left-4 w-96 h-96 bg-blue-500/10 rounded-full blur-3xl theme-orb"></div>
        <div className="absolute bottom-0 -right-4 w-96 h-96 bg-purple-500/10 rounded-full blur-3xl theme-orb"></div>
        <div className="absolute top-1/2 left-1/2 w-96 h-96 bg-green-500/10 rounded-full blur-3xl theme-orb"></div>
      </div>

      <div className="max-w-7xl mx-auto space-y-6 relative z-10">
        {/* Header */}
        <header className="terminal-window animate-fade-in">
          <div className="terminal-header">
            <div className="terminal-dot bg-red-500"></div>
            <div className="terminal-dot bg-yellow-400"></div>
            <div className="terminal-dot bg-green-500"></div>
            <span className="ml-2 text-lg font-bold theme-text-primary">ADRA System Dashboard</span>
          </div>
          <div className="p-6">
            <div className="flex items-center justify-between flex-wrap gap-4">
              <div className="flex items-center gap-4">
                <div className="relative">
                  <Database className="w-10 h-10 text-blue-500" />
                  <div className="absolute -top-1 -right-1 w-4 h-4 bg-green-500 rounded-full animate-pulse-glow"></div>
                </div>
                <div>
                  <h1 className="text-3xl font-bold bg-gradient-to-r from-blue-400 to-purple-400 bg-clip-text text-transparent">
                    Autonomous Database Reliability Agent
                  </h1>
                  <p className="text-sm theme-text-secondary mt-1">
                    AI-powered agents autonomously monitoring and optimizing your database in real-time
                  </p>
                </div>
              </div>
              <div className="flex items-center gap-3">
                <button
                  onClick={toggleTheme}
                  className="theme-toggle-btn"
                  aria-label="Toggle theme"
                  title={`Switch to ${theme === 'dark' ? 'light' : 'dark'} mode`}
                >
                  {theme === 'dark' ? (
                    <Sun className="w-5 h-5" />
                  ) : (
                    <Moon className="w-5 h-5" />
                  )}
                </button>
                {isConnected ? (
                  <div className="status-badge bg-green-500/20 text-green-400 border border-green-500/30">
                    <Wifi className="w-4 h-4" />
                    <span>Connected</span>
                  </div>
                ) : (
                  <div className="status-badge bg-red-500/20 text-red-400 border border-red-500/30">
                    <WifiOff className="w-4 h-4" />
                    <span>Disconnected</span>
                  </div>
                )}
              </div>
            </div>
          </div>
        </header>

        {/* Main Content */}
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Thought Stream (Full Width on Left) */}
          <div className="lg:col-span-2 h-[700px] animate-fade-in">
            <ThoughtStream thoughts={thoughts} />
          </div>

          {/* Right Sidebar */}
          <div className="space-y-6 animate-fade-in" style={{animationDelay: '0.1s'}}>
            {/* Quick Actions */}
            <div className="terminal-window">
              <div className="terminal-header">
                <div className="terminal-dot bg-red-500"></div>
                <div className="terminal-dot bg-yellow-400"></div>
                <div className="terminal-dot bg-green-500"></div>
                <span className="ml-2 text-sm font-semibold theme-text-primary flex items-center gap-2">
                  <Zap className="w-4 h-4" />
                  Quick Actions
                </span>
              </div>
              <div className="p-4 space-y-3">
                <button
                  onClick={() => getRecentThoughts(20)}
                  className="btn-primary w-full flex items-center justify-center gap-2"
                  disabled={!isConnected}
                >
                  <Activity className="w-4 h-4" />
                  Load Recent Thoughts
                </button>
                <button
                  onClick={async () => {
                    try {
                      const res = await fetch(`${API_URL}/api/test/simulate-workflow`, {
                        method: 'POST',
                      });
                      const data = await res.json();
                      console.log('Workflow simulated:', data);
                    } catch (err) {
                      console.error('Error:', err);
                    }
                  }}
                  className="btn-secondary w-full flex items-center justify-center gap-2"
                  disabled={!isConnected}
                >
                  <Zap className="w-4 h-4" />
                  Simulate Workflow
                </button>
                <button
                  onClick={async () => {
                    try {
                      const res = await fetch(`${API_URL}/api/test/broadcast-thought`, {
                        method: 'POST',
                      });
                      const data = await res.json();
                      console.log('Thought broadcasted:', data);
                    } catch (err) {
                      console.error('Error:', err);
                    }
                  }}
                  className="btn-secondary w-full flex items-center justify-center gap-2"
                  disabled={!isConnected}
                >
                  <Activity className="w-4 h-4" />
                  Broadcast Test Thought
                </button>
              </div>
            </div>

            {/* Statistics */}
            <div className="terminal-window">
              <div className="terminal-header">
                <div className="terminal-dot bg-red-500"></div>
                <div className="terminal-dot bg-yellow-400"></div>
                <div className="terminal-dot bg-green-500"></div>
                <span className="ml-2 text-sm font-semibold theme-text-primary flex items-center gap-2">
                  <Activity className="w-4 h-4" />
                  System Metrics
                </span>
              </div>
              <div className="p-4 space-y-3">
                <div className="stat-card">
                  <div className="flex items-center gap-2">
                    <div className={`w-2 h-2 rounded-full ${isConnected ? 'bg-green-500 animate-pulse-glow' : 'bg-red-500'}`}></div>
                    <span className="text-sm theme-text-secondary">Connection</span>
                  </div>
                  <span className={`text-sm font-bold ${isConnected ? 'text-green-400' : 'text-red-400'}`}>
                    {isConnected ? 'ONLINE' : 'OFFLINE'}
                  </span>
                </div>
                <div className="stat-card">
                  <div className="flex items-center gap-2">
                    <Brain className="w-4 h-4 text-blue-400" />
                    <span className="text-sm theme-text-secondary">Thoughts</span>
                  </div>
                  <span className="text-lg font-bold text-blue-400">{thoughts.length}</span>
                </div>
                <div className="stat-card">
                  <div className="flex items-center gap-2">
                    <Shield className="w-4 h-4 text-purple-400" />
                    <span className="text-sm theme-text-secondary">Active Agents</span>
                  </div>
                  <span className="text-lg font-bold text-purple-400">
                    {new Set(thoughts.map(t => t.agentName)).size}
                  </span>
                </div>
              </div>
            </div>

            {/* Agent Info */}
            <div className="terminal-window">
              <div className="terminal-header">
                <div className="terminal-dot bg-red-500"></div>
                <div className="terminal-dot bg-yellow-400"></div>
                <div className="terminal-dot bg-green-500"></div>
                <span className="ml-2 text-sm font-semibold theme-text-primary flex items-center gap-2">
                  <Shield className="w-4 h-4" />
                  Agent Information
                </span>
              </div>
              <div className="p-4 space-y-3">
                <p className="text-xs theme-text-secondary leading-relaxed">
                  <strong className="theme-text-primary font-semibold">ADRA</strong> leverages AI agents to autonomously monitor
                  SQL Server databases and propose intelligent optimizations.
                </p>
                <div className="space-y-2">
                  <div className="flex items-center gap-3 p-2 rounded-lg bg-blue-500/10 border border-blue-500/20">
                    <Database className="w-5 h-5 text-agent-dba" />
                    <div>
                      <p className="text-xs font-semibold text-agent-dba">DBA Agent</p>
                      <p className="text-xs theme-text-tertiary">Query analysis & optimization</p>
                    </div>
                  </div>
                  <div className="flex items-center gap-3 p-2 rounded-lg bg-purple-500/10 border border-purple-500/20">
                    <Shield className="w-5 h-5 text-agent-safety" />
                    <div>
                      <p className="text-xs font-semibold text-agent-safety">Safety Agent</p>
                      <p className="text-xs theme-text-tertiary">Change validation & safety</p>
                    </div>
                  </div>
                  <div className="flex items-center gap-3 p-2 rounded-lg bg-green-500/10 border border-green-500/20">
                    <Activity className="w-5 h-5 text-agent-orchestrator" />
                    <div>
                      <p className="text-xs font-semibold text-agent-orchestrator">Orchestrator</p>
                      <p className="text-xs theme-text-tertiary">Workflow coordination</p>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

export default App;
