import { Injectable } from '@angular/core';
import { HttpClient, HttpParams, HttpHeaders } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';

export interface ApiError {
  error: string;
  statusCode?: number;
  details?: any;
}

/**
 * Service for making HTTP requests to the FinChart API
 * Provides a wrapper around Angular HttpClient with error handling
 */
@Injectable({
  providedIn: 'root'
})
export class ApiService {
  private readonly baseUrl = 'http://localhost:5244/api';

  constructor(private http: HttpClient) {}

  /**
   * Performs a GET request
   * @param endpoint The API endpoint (e.g., 'marketdata/candles')
   * @param params Optional query parameters
   * @returns Observable of the response
   */
  get<T>(endpoint: string, params?: { [key: string]: any }): Observable<T> {
    const httpParams = this.buildHttpParams(params);
    return this.http
      .get<T>(`${this.baseUrl}/${endpoint}`, { params: httpParams })
      .pipe(catchError(this.handleError));
  }

  /**
   * Performs a POST request
   * @param endpoint The API endpoint
   * @param body The request body
   * @returns Observable of the response
   */
  post<T>(endpoint: string, body: any): Observable<T> {
    return this.http
      .post<T>(`${this.baseUrl}/${endpoint}`, body, this.getHeaders())
      .pipe(catchError(this.handleError));
  }

  /**
   * Performs a PUT request
   * @param endpoint The API endpoint
   * @param body The request body
   * @returns Observable of the response
   */
  put<T>(endpoint: string, body: any): Observable<T> {
    return this.http
      .put<T>(`${this.baseUrl}/${endpoint}`, body, this.getHeaders())
      .pipe(catchError(this.handleError));
  }

  /**
   * Performs a DELETE request
   * @param endpoint The API endpoint
   * @returns Observable of the response
   */
  delete<T>(endpoint: string): Observable<T> {
    return this.http
      .delete<T>(`${this.baseUrl}/${endpoint}`)
      .pipe(catchError(this.handleError));
  }

  /**
   * Performs a PATCH request
   * @param endpoint The API endpoint
   * @param body The request body
   * @returns Observable of the response
   */
  patch<T>(endpoint: string, body: any): Observable<T> {
    return this.http
      .patch<T>(`${this.baseUrl}/${endpoint}`, body, this.getHeaders())
      .pipe(catchError(this.handleError));
  }

  // Market Data API methods
  getCandles(
    exchange: string,
    symbol: string,
    timeframe: string,
    from: Date,
    to: Date
  ): Observable<any> {
    const params = {
      exchange,
      timeframe,
      from: from.toISOString(),
      to: to.toISOString()
    };
    return this.get(`marketdata/${symbol}/candles`, params);
  }

  getSymbols(): Observable<string[]> {
    return this.get<string[]>('marketdata/symbols');
  }

  getTimeframes(): Observable<string[]> {
    return this.get<string[]>('marketdata/timeframes');
  }

  // Chart API methods
  getChartCandles(
    symbol: string,
    exchange: string,
    timeframe: string,
    from: Date,
    to: Date
  ): Observable<any> {
    const params = {
      exchange,
      timeframe,
      from: from.toISOString(),
      to: to.toISOString()
    };
    return this.get(`charts/${symbol}/candles`, params);
  }

  getLatestCandle(symbol: string, exchange: string, timeframe: string): Observable<any> {
    const params = { exchange, timeframe };
    return this.get(`charts/${symbol}/latest`, params);
  }

  // Order Book API methods
  getCurrentOrderBook(symbol: string, exchange: string): Observable<any> {
    const params = { exchange };
    return this.get(`orderbook/${symbol}/current`, params);
  }

  getOrderBookHeatmap(
    symbol: string,
    exchange: string,
    from: Date,
    to: Date,
    sampleCount: number = 100
  ): Observable<any> {
    const params = {
      exchange,
      from: from.toISOString(),
      to: to.toISOString(),
      sampleCount: sampleCount.toString()
    };
    return this.get(`orderbook/${symbol}/heatmap`, params);
  }

  // Analytics API methods
  getSpaghettiChart(anchorPointId?: string, topN: number = 200): Observable<any> {
    const params: any = { topN };
    if (anchorPointId) {
      params.anchorPointId = anchorPointId;
    }
    return this.get('analytics/spaghetti', params);
  }

  getAnchorPoints(): Observable<any> {
    return this.get('analytics/anchor-points');
  }

  createAnchorPoint(name: string, anchorTime: Date, description?: string): Observable<any> {
    return this.post('analytics/anchor-points', { name, anchorTime, description });
  }

  updateAnchorPoint(
    id: string,
    name: string,
    anchorTime: Date,
    description?: string
  ): Observable<any> {
    return this.put(`analytics/anchor-points/${id}`, { name, anchorTime, description });
  }

  deleteAnchorPoint(id: string): Observable<any> {
    return this.delete(`analytics/anchor-points/${id}`);
  }

  /**
   * Builds HttpParams from a plain object
   */
  private buildHttpParams(params?: { [key: string]: any }): HttpParams {
    let httpParams = new HttpParams();
    if (params) {
      Object.keys(params).forEach((key) => {
        const value = params[key];
        if (value !== null && value !== undefined) {
          httpParams = httpParams.set(key, value.toString());
        }
      });
    }
    return httpParams;
  }

  /**
   * Returns HTTP headers for requests
   */
  private getHeaders(): { headers: HttpHeaders } {
    return {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    };
  }

  /**
   * Handles HTTP errors
   */
  private handleError(error: any): Observable<never> {
    const apiError: ApiError = {
      error: error.error?.error || error.message || 'An unexpected error occurred',
      statusCode: error.status,
      details: error.error
    };

    console.error('API Error:', apiError);
    return throwError(() => apiError);
  }
}
