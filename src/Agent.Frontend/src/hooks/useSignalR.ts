import { useEffect, useState, useCallback } from 'react';
import * as signalR from '@microsoft/signalr';

export interface AgentThought {
  id: number;
  proposalId: number | null;
  agentName: string;
  thoughtType: string;
  content: string;
  metadata: string | null;
  timestamp: string;
}

export interface ProposalStatus {
  proposalId: number;
  oldStatus: string;
  newStatus: string;
  changedBy: string | null;
  timestamp: string;
}

export interface WorkflowEvent {
  eventType: string;
  data: any;
  timestamp: string;
}

export const useSignalR = (hubUrl: string) => {
  const [connection, setConnection] = useState<signalR.HubConnection | null>(null);
  const [isConnected, setIsConnected] = useState(false);
  const [thoughts, setThoughts] = useState<AgentThought[]>([]);

  useEffect(() => {
    const newConnection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Information)
      .build();

    setConnection(newConnection);

    return () => {
      newConnection.stop();
    };
  }, [hubUrl]);

  useEffect(() => {
    if (connection) {
      connection
        .start()
        .then(() => {
          console.log('Connected to SignalR');
          setIsConnected(true);

          // Auto-subscribe to all thoughts
          connection.invoke('SubscribeToAllThoughts');
        })
        .catch((err) => console.error('SignalR Connection Error: ', err));

      connection.on('Connected', (data) => {
        console.log('Connected event:', data);
      });

      connection.on('NewThought', (thought: AgentThought) => {
        console.log('New thought:', thought);
        setThoughts((prev) => [thought, ...prev].slice(0, 100)); // Keep last 100
      });

      connection.on('Subscribed', (data) => {
        console.log('Subscribed:', data);
      });

      connection.on('WorkflowEvent', (event: WorkflowEvent) => {
        console.log('Workflow event:', event);
      });

      connection.on('ProposalStatusChanged', (status: ProposalStatus) => {
        console.log('Status changed:', status);
      });

      connection.on('Error', (error) => {
        console.error('SignalR error:', error);
      });

      connection.onreconnecting(() => {
        console.log('Reconnecting...');
        setIsConnected(false);
      });

      connection.onreconnected(() => {
        console.log('Reconnected!');
        setIsConnected(true);
        // Re-subscribe after reconnect
        connection.invoke('SubscribeToAllThoughts');
      });

      connection.onclose(() => {
        console.log('Connection closed');
        setIsConnected(false);
      });
    }
  }, [connection]);

  const getRecentThoughts = useCallback(
    async (count: number = 20) => {
      if (connection && isConnected) {
        try {
          await connection.invoke('GetRecentThoughts', count);
        } catch (err) {
          console.error('Error getting recent thoughts:', err);
        }
      }
    },
    [connection, isConnected]
  );

  const subscribeToProposal = useCallback(
    async (proposalId: number) => {
      if (connection && isConnected) {
        try {
          await connection.invoke('SubscribeToProposal', proposalId);
        } catch (err) {
          console.error('Error subscribing to proposal:', err);
        }
      }
    },
    [connection, isConnected]
  );

  return {
    isConnected,
    thoughts,
    getRecentThoughts,
    subscribeToProposal,
  };
};
