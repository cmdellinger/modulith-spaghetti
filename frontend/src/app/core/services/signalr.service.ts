import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { BehaviorSubject, Observable } from 'rxjs';

export enum ConnectionState {
  Connected = 'Connected',
  Connecting = 'Connecting',
  Disconnected = 'Disconnected',
  Reconnecting = 'Reconnecting'
}

export interface HubConnection {
  connection: signalR.HubConnection;
  state: ConnectionState;
}

/**
 * Service for managing SignalR connections to backend hubs
 * Supports multiple hub connections with automatic reconnection
 */
@Injectable({
  providedIn: 'root'
})
export class SignalRService {
  private readonly baseUrl = 'http://localhost:5244'; // API base URL
  private connections = new Map<string, signalR.HubConnection>();
  private connectionStates = new Map<string, BehaviorSubject<ConnectionState>>();

  constructor() {}

  /**
   * Creates or retrieves a connection to a specific hub
   * @param hubName The hub name (e.g., 'marketdata', 'charts', 'orderbook')
   * @returns The hub connection
   */
  getConnection(hubName: string): signalR.HubConnection {
    if (!this.connections.has(hubName)) {
      const connection = new signalR.HubConnectionBuilder()
        .withUrl(`${this.baseUrl}/hubs/${hubName}`)
        .withAutomaticReconnect({
          nextRetryDelayInMilliseconds: (retryContext) => {
            // Exponential backoff: 0s, 2s, 10s, 30s, 60s
            if (retryContext.previousRetryCount === 0) return 0;
            if (retryContext.previousRetryCount === 1) return 2000;
            if (retryContext.previousRetryCount === 2) return 10000;
            if (retryContext.previousRetryCount === 3) return 30000;
            return 60000;
          }
        })
        .configureLogging(signalR.LogLevel.Information)
        .build();

      // Setup reconnection state tracking
      const stateSubject = new BehaviorSubject<ConnectionState>(ConnectionState.Disconnected);
      this.connectionStates.set(hubName, stateSubject);

      connection.onreconnecting(() => {
        console.log(`${hubName} hub: Reconnecting...`);
        stateSubject.next(ConnectionState.Reconnecting);
      });

      connection.onreconnected(() => {
        console.log(`${hubName} hub: Reconnected`);
        stateSubject.next(ConnectionState.Connected);
      });

      connection.onclose((error) => {
        console.log(`${hubName} hub: Connection closed`, error);
        stateSubject.next(ConnectionState.Disconnected);
      });

      this.connections.set(hubName, connection);
    }

    return this.connections.get(hubName)!;
  }

  /**
   * Connects to a specific hub
   * @param hubName The hub name
   * @returns Promise that resolves when connected
   */
  async connect(hubName: string): Promise<void> {
    const connection = this.getConnection(hubName);
    const stateSubject = this.connectionStates.get(hubName)!;

    if (connection.state === signalR.HubConnectionState.Disconnected) {
      try {
        stateSubject.next(ConnectionState.Connecting);
        await connection.start();
        stateSubject.next(ConnectionState.Connected);
        console.log(`${hubName} hub: Connected successfully`);
      } catch (error) {
        console.error(`${hubName} hub: Connection failed`, error);
        stateSubject.next(ConnectionState.Disconnected);
        throw error;
      }
    }
  }

  /**
   * Disconnects from a specific hub
   * @param hubName The hub name
   * @returns Promise that resolves when disconnected
   */
  async disconnect(hubName: string): Promise<void> {
    const connection = this.connections.get(hubName);
    if (connection) {
      await connection.stop();
      const stateSubject = this.connectionStates.get(hubName);
      if (stateSubject) {
        stateSubject.next(ConnectionState.Disconnected);
      }
      console.log(`${hubName} hub: Disconnected`);
    }
  }

  /**
   * Gets the connection state for a hub
   * @param hubName The hub name
   * @returns Observable of connection state
   */
  getConnectionState(hubName: string): Observable<ConnectionState> {
    if (!this.connectionStates.has(hubName)) {
      this.getConnection(hubName); // Initialize connection
    }
    return this.connectionStates.get(hubName)!.asObservable();
  }

  /**
   * Invokes a method on the hub
   * @param hubName The hub name
   * @param methodName The method name
   * @param args The method arguments
   * @returns Promise with the method result
   */
  async invoke<T = any>(hubName: string, methodName: string, ...args: any[]): Promise<T> {
    const connection = this.getConnection(hubName);
    if (connection.state !== signalR.HubConnectionState.Connected) {
      await this.connect(hubName);
    }
    return connection.invoke<T>(methodName, ...args);
  }

  /**
   * Registers a handler for server-side method calls
   * @param hubName The hub name
   * @param methodName The method name to listen for
   * @param handler The callback function
   */
  on(hubName: string, methodName: string, handler: (...args: any[]) => void): void {
    const connection = this.getConnection(hubName);
    connection.on(methodName, handler);
  }

  /**
   * Unregisters a handler for server-side method calls
   * @param hubName The hub name
   * @param methodName The method name
   */
  off(hubName: string, methodName: string): void {
    const connection = this.connections.get(hubName);
    if (connection) {
      connection.off(methodName);
    }
  }

  /**
   * Disconnects all hub connections
   */
  async disconnectAll(): Promise<void> {
    const disconnectPromises = Array.from(this.connections.keys()).map(
      hubName => this.disconnect(hubName)
    );
    await Promise.all(disconnectPromises);
  }
}
