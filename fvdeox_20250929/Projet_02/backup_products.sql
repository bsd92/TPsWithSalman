--
-- PostgreSQL database dump
--

\restrict mru9cigyb2ruBG7vRxgFsMe4Sg4WE7ckVsVA5zQ7rEo8cZbCHcopcWBebtQMuh3

-- Dumped from database version 15.14
-- Dumped by pg_dump version 15.14

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: products_v2; Type: TABLE; Schema: public; Owner: admin
--

CREATE TABLE public.products_v2 (
    id integer NOT NULL,
    name character varying(255) NOT NULL,
    sku character varying(100) NOT NULL,
    description text,
    supplier_id integer,
    quantity integer DEFAULT 0 NOT NULL,
    price numeric(10,2) NOT NULL,
    reorder_level integer DEFAULT 10,
    category character varying(100),
    is_active boolean DEFAULT true,
    created_at timestamp without time zone DEFAULT now(),
    updated_at timestamp without time zone DEFAULT now(),
    CONSTRAINT products_v2_price_check CHECK ((price >= (0)::numeric)),
    CONSTRAINT products_v2_quantity_check CHECK ((quantity >= 0))
);


ALTER TABLE public.products_v2 OWNER TO admin;

--
-- Name: products_v2_id_seq; Type: SEQUENCE; Schema: public; Owner: admin
--

CREATE SEQUENCE public.products_v2_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER TABLE public.products_v2_id_seq OWNER TO admin;

--
-- Name: products_v2_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: admin
--

ALTER SEQUENCE public.products_v2_id_seq OWNED BY public.products_v2.id;


--
-- Name: products_v2 id; Type: DEFAULT; Schema: public; Owner: admin
--

ALTER TABLE ONLY public.products_v2 ALTER COLUMN id SET DEFAULT nextval('public.products_v2_id_seq'::regclass);


--
-- Data for Name: products_v2; Type: TABLE DATA; Schema: public; Owner: admin
--

COPY public.products_v2 (id, name, sku, description, supplier_id, quantity, price, reorder_level, category, is_active, created_at, updated_at) FROM stdin;
3	Keyboard Mechanical	KEY-MEC-001	\N	2	150	129.99	20	Accessories	t	2025-10-14 14:06:21.477415	2025-10-14 14:06:21.477415
4	Monitor 27"	MON-27-001	\N	3	75	399.99	10	Monitors	t	2025-10-14 14:06:21.477415	2025-10-14 14:06:21.477415
2	Mouse Logitech MX	MOU-LOG-001	\N	2	197	79.99	20	Accessories	t	2025-10-14 14:06:21.477415	2025-10-14 14:06:21.477415
1	Laptop Dell XPS 15	LAP-DEL-001	\N	1	200	1169.99	5	Computers	t	2025-10-14 14:06:21.477415	2025-10-14 16:17:31.906391
\.


--
-- Name: products_v2_id_seq; Type: SEQUENCE SET; Schema: public; Owner: admin
--

SELECT pg_catalog.setval('public.products_v2_id_seq', 5, true);


--
-- Name: products_v2 products_v2_pkey; Type: CONSTRAINT; Schema: public; Owner: admin
--

ALTER TABLE ONLY public.products_v2
    ADD CONSTRAINT products_v2_pkey PRIMARY KEY (id);


--
-- Name: products_v2 products_v2_sku_key; Type: CONSTRAINT; Schema: public; Owner: admin
--

ALTER TABLE ONLY public.products_v2
    ADD CONSTRAINT products_v2_sku_key UNIQUE (sku);


--
-- Name: idx_active_products; Type: INDEX; Schema: public; Owner: admin
--

CREATE INDEX idx_active_products ON public.products_v2 USING btree (name) WHERE (is_active = true);


--
-- Name: idx_products_v2_active_category; Type: INDEX; Schema: public; Owner: admin
--

CREATE INDEX idx_products_v2_active_category ON public.products_v2 USING btree (is_active, category);


--
-- Name: idx_products_v2_category; Type: INDEX; Schema: public; Owner: admin
--

CREATE INDEX idx_products_v2_category ON public.products_v2 USING btree (category);


--
-- Name: idx_products_v2_sku; Type: INDEX; Schema: public; Owner: admin
--

CREATE INDEX idx_products_v2_sku ON public.products_v2 USING btree (sku);


--
-- Name: idx_products_v2_supplier_id; Type: INDEX; Schema: public; Owner: admin
--

CREATE INDEX idx_products_v2_supplier_id ON public.products_v2 USING btree (supplier_id);


--
-- Name: products_v2 product_stock_change; Type: TRIGGER; Schema: public; Owner: admin
--

CREATE TRIGGER product_stock_change AFTER UPDATE ON public.products_v2 FOR EACH ROW WHEN ((old.quantity IS DISTINCT FROM new.quantity)) EXECUTE FUNCTION public.log_stock_movement();


--
-- Name: products_v2 update_products_v2_updated_at; Type: TRIGGER; Schema: public; Owner: admin
--

CREATE TRIGGER update_products_v2_updated_at BEFORE UPDATE ON public.products_v2 FOR EACH ROW EXECUTE FUNCTION public.update_updated_at_column();


--
-- Name: products_v2 products_v2_supplier_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: admin
--

ALTER TABLE ONLY public.products_v2
    ADD CONSTRAINT products_v2_supplier_id_fkey FOREIGN KEY (supplier_id) REFERENCES public.suppliers(id) ON DELETE SET NULL;


--
-- PostgreSQL database dump complete
--

\unrestrict mru9cigyb2ruBG7vRxgFsMe4Sg4WE7ckVsVA5zQ7rEo8cZbCHcopcWBebtQMuh3

