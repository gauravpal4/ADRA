import { useSignalR } from './hooks/useSignalR';
import { ThoughtStream } from './components/ThoughtStream';
import { Activity, Wifi, WifiOff } from 'lucide-react';
import './App.css';

const API_URL = 'http://localhost:5186';
const HUB_URL = `${API_URL}/hubs/thoughtstream`;

function App() {
  const { isConnected, thoughts, getRecentThoughts } = useSignalR(HUB_URL);

  return (
    <div className="min-h-screen bg-terminal-bg p-4">
      <div className="max-w-7xl mx-auto space-y-4">
        {/* Header */}
        <header className="terminal-window">
          <div className="terminal-header">
            <div className="terminal-dot bg-red-500"></div>
            <div className="terminal-dot bg-yellow-500"></div>
            <div className="terminal-dot bg-green-500"></div>
            <span className="ml-2 text-xl font-bold">ADRA - Autonomous Database Reliability Agent</span>
          </div>
          <div className="p-4 flex items-center justify-between">
            <div className="flex items-center gap-4">
              <Activity className="w-6 h-6 text-green-500 animate-pulse" />
              <div>
                <h1 className="text-2xl font-bold text-white">
                  Real-Time Database Optimization
                </h1>
                <p className="text-sm text-gray-400">
                  AI agents autonomously monitoring and optimizing your database
                </p>
              </div>
            </div>
            <div className="flex items-center gap-2">
              {isConnected ? (
                <>
                  <Wifi className="w-5 h-5 text-green-500" />
                  <span className="text-sm text-green-500">Connected</span>
                </>
              ) : (
                <>
                  <WifiOff className="w-5 h-5 text-red-500" />
                  <span className="text-sm text-red-500">Disconnected</span>
                </>
              )}
            </div>
          </div>
        </header>

        {/* Main Content */}
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
          {/* Thought Stream (Full Width on Left) */}
          <div className="lg:col-span-2 h-[600px]">
            <ThoughtStream thoughts={thoughts} />
          </div>

          {/* Actions Panel */}
          <div className="space-y-4">
            <div className="terminal-window">
              <div className="terminal-header">
                <div className="terminal-dot bg-red-500"></div>
                <div className="terminal-dot bg-yellow-500"></div>
                <div className="terminal-dot bg-green-500"></div>
                <span className="ml-2 text-sm text-gray-400">Actions</span>
              </div>
              <div className="p-4 space-y-2">
                <button
                  onClick={() => getRecentThoughts(20)}
                  className="btn-primary w-full"
                  disabled={!isConnected}
                >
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
                  className="btn-secondary w-full"
                  disabled={!isConnected}
                >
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
                  className="btn-secondary w-full"
                  disabled={!isConnected}
                >
                  Broadcast Test Thought
                </button>
              </div>
            </div>

            {/* Stats */}
            <div className="terminal-window">
              <div className="terminal-header">
                <div className="terminal-dot bg-red-500"></div>
                <div className="terminal-dot bg-yellow-500"></div>
                <div className="terminal-dot bg-green-500"></div>
                <span className="ml-2 text-sm text-gray-400">Statistics</span>
              </div>
              <div className="p-4 space-y-3">
                <div className="flex justify-between items-center">
                  <span className="text-sm text-gray-400">Connection Status</span>
                  <span className={`text-sm font-bold ${isConnected ? 'text-green-500' : 'text-red-500'}`}>
                    {isConnected ? 'ONLINE' : 'OFFLINE'}
                  </span>
                </div>
                <div className="flex justify-between items-center">
                  <span className="text-sm text-gray-400">Thoughts Received</span>
                  <span className="text-sm font-bold text-blue-500">{thoughts.length}</span>
                </div>
                <div className="flex justify-between items-center">
                  <span className="text-sm text-gray-400">Active Agents</span>
                  <span className="text-sm font-bold text-purple-500">
                    {new Set(thoughts.map(t => t.agentName)).size}
                  </span>
                </div>
              </div>
            </div>

            {/* Info */}
            <div className="terminal-window">
              <div className="terminal-header">
                <div className="terminal-dot bg-red-500"></div>
                <div className="terminal-dot bg-yellow-500"></div>
                <div className="terminal-dot bg-green-500"></div>
                <span className="ml-2 text-sm text-gray-400">About</span>
              </div>
              <div className="p-4 text-xs text-gray-400 space-y-2">
                <p>
                  <strong className="text-white">ADRA</strong> uses AI agents to autonomously monitor
                  SQL Server databases and propose optimizations.
                </p>
                <div className="space-y-1">
                  <p className="text-agent-dba">?? DBA Agent - Analyzes queries</p>
                  <p className="text-agent-safety">??? Safety Agent - Validates changes</p>
                  <p className="text-agent-orchestrator">?? Orchestrator - Coordinates workflow</p>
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
