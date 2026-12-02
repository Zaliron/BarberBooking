--
-- PostgreSQL database dump
--

\restrict GHtg8oyh1WNmFPnZfe6x3wBVaHR5rHn2GOrdQFxhb1uExaNGSBjOyKeIdHY7uIw

-- Dumped from database version 18.6 (Postgres.app)
-- Dumped by pg_dump version 18.6 (Postgres.app)

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

--
-- Name: btree_gist; Type: EXTENSION; Schema: -; Owner: -
--

CREATE EXTENSION IF NOT EXISTS btree_gist WITH SCHEMA public;


--
-- Name: EXTENSION btree_gist; Type: COMMENT; Schema: -; Owner: -
--

COMMENT ON EXTENSION btree_gist IS 'support for indexing common datatypes in GiST';


--
-- Name: appointment_status_domain; Type: DOMAIN; Schema: public; Owner: -
--

CREATE DOMAIN public.appointment_status_domain AS character varying(20)
	CONSTRAINT appointment_status_domain_check CHECK (((VALUE)::text = ANY ((ARRAY['Ожидает'::character varying, 'Подтверждена'::character varying, 'Выполнена'::character varying, 'Отменена'::character varying])::text[])));


--
-- Name: duration_domain; Type: DOMAIN; Schema: public; Owner: -
--

CREATE DOMAIN public.duration_domain AS smallint
	CONSTRAINT duration_domain_check CHECK (((VALUE >= 15) AND (VALUE <= 180)));


--
-- Name: email_domain; Type: DOMAIN; Schema: public; Owner: -
--

CREATE DOMAIN public.email_domain AS character varying(120)
	CONSTRAINT email_domain_check CHECK (((VALUE IS NULL) OR ((VALUE)::text ~ '^[^@\s]+@[^@\s]+\.[A-Za-zА-Яа-я]{2,}$'::text)));


--
-- Name: experience_domain; Type: DOMAIN; Schema: public; Owner: -
--

CREATE DOMAIN public.experience_domain AS smallint
	CONSTRAINT experience_domain_check CHECK (((VALUE >= 0) AND (VALUE <= 70)));


--
-- Name: login_domain; Type: DOMAIN; Schema: public; Owner: -
--

CREATE DOMAIN public.login_domain AS character varying(80)
	CONSTRAINT login_domain_check CHECK (((VALUE)::text ~ '^[A-Za-z0-9_.-]{3,80}$'::text));


--
-- Name: phone_domain; Type: DOMAIN; Schema: public; Owner: -
--

CREATE DOMAIN public.phone_domain AS character varying(30)
	CONSTRAINT phone_domain_check CHECK (((VALUE IS NULL) OR ((VALUE)::text ~ '^\+?[0-9\s\-()]{7,25}$'::text)));


--
-- Name: price_domain; Type: DOMAIN; Schema: public; Owner: -
--

CREATE DOMAIN public.price_domain AS numeric(10,2)
	CONSTRAINT price_domain_check CHECK ((VALUE >= (0)::numeric));


--
-- Name: fn_touch_updated_at(); Type: FUNCTION; Schema: public; Owner: -
--

CREATE FUNCTION public.fn_touch_updated_at() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
BEGIN
    NEW.updated_at := now();
    RETURN NEW;
END;
$$;


SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: appointments; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.appointments (
    id bigint NOT NULL,
    client_id bigint NOT NULL,
    barber_id bigint NOT NULL,
    service_id bigint NOT NULL,
    starts_at timestamp(0) without time zone NOT NULL,
    duration_minutes public.duration_domain NOT NULL,
    price public.price_domain NOT NULL,
    status public.appointment_status_domain DEFAULT 'Ожидает'::character varying NOT NULL,
    comment character varying(300),
    created_by bigint,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    ends_at timestamp(0) without time zone GENERATED ALWAYS AS ((starts_at + make_interval(mins => (duration_minutes)::integer))) STORED,
    CONSTRAINT ck_appointments_slot CHECK (((EXTRACT(minute FROM starts_at) = ANY (ARRAY[(0)::numeric, (30)::numeric])) AND (EXTRACT(second FROM starts_at) = (0)::numeric) AND ((EXTRACT(hour FROM starts_at) >= (9)::numeric) AND (EXTRACT(hour FROM starts_at) <= (19)::numeric)))),
    CONSTRAINT ck_appointments_working_hours CHECK (((starts_at + make_interval(mins => (duration_minutes)::integer)) <= (date_trunc('day'::text, starts_at) + '20:00:00'::interval)))
);


--
-- Name: appointments_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.appointments ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.appointments_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: barbers; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.barbers (
    id bigint NOT NULL,
    full_name character varying(120) NOT NULL,
    phone public.phone_domain,
    specialization character varying(120),
    experience_years public.experience_domain DEFAULT 0 NOT NULL,
    is_active boolean DEFAULT true NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT barbers_experience_years_check CHECK ((((experience_years)::smallint >= 0) AND ((experience_years)::smallint <= 70))),
    CONSTRAINT ck_barbers_name CHECK ((length(btrim((full_name)::text)) >= 2))
);


--
-- Name: barbers_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.barbers ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.barbers_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: roles; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.roles (
    id smallint NOT NULL,
    code character varying(20) NOT NULL,
    name character varying(60) NOT NULL
);


--
-- Name: services; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.services (
    id bigint NOT NULL,
    name character varying(120) NOT NULL,
    description character varying(300),
    price public.price_domain NOT NULL,
    duration_minutes public.duration_domain DEFAULT 60 NOT NULL,
    is_active boolean DEFAULT true NOT NULL,
    CONSTRAINT services_duration_minutes_check CHECK ((((duration_minutes)::smallint >= 15) AND ((duration_minutes)::smallint <= 180))),
    CONSTRAINT services_price_check CHECK (((price)::numeric > (0)::numeric))
);


--
-- Name: services_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.services ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.services_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: users; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.users (
    id bigint NOT NULL,
    login public.login_domain NOT NULL,
    full_name character varying(120) NOT NULL,
    phone public.phone_domain,
    email public.email_domain,
    password_hash bytea NOT NULL,
    password_salt bytea NOT NULL,
    role_id smallint NOT NULL,
    is_active boolean DEFAULT true NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT ck_users_fullname CHECK ((length(btrim((full_name)::text)) >= 2)),
    CONSTRAINT ck_users_hash_len CHECK ((octet_length(password_hash) = 32)),
    CONSTRAINT ck_users_login_fmt CHECK (((login)::text ~ '^[A-Za-z0-9_.-]{3,80}$'::text)),
    CONSTRAINT ck_users_salt_len CHECK ((octet_length(password_salt) = 16))
);


--
-- Name: users_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.users ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public.users_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: v_appointments; Type: VIEW; Schema: public; Owner: -
--

CREATE VIEW public.v_appointments AS
 SELECT a.id,
    a.client_id,
    u.full_name AS client_name,
    u.phone AS client_phone,
    a.barber_id,
    b.full_name AS barber_name,
    a.service_id,
    s.name AS service_name,
    a.price,
    a.duration_minutes,
    a.starts_at,
    a.ends_at,
    a.status,
    a.comment,
    a.created_at
   FROM (((public.appointments a
     JOIN public.users u ON ((u.id = a.client_id)))
     JOIN public.barbers b ON ((b.id = a.barber_id)))
     JOIN public.services s ON ((s.id = a.service_id)));


--
-- Name: appointments appointments_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.appointments
    ADD CONSTRAINT appointments_pkey PRIMARY KEY (id);


--
-- Name: barbers barbers_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.barbers
    ADD CONSTRAINT barbers_pkey PRIMARY KEY (id);


--
-- Name: appointments ex_appointments_barber_slot; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.appointments
    ADD CONSTRAINT ex_appointments_barber_slot EXCLUDE USING gist (barber_id WITH =, tsrange(starts_at, ends_at, '[)'::text) WITH &&) WHERE (((status)::text <> 'Отменена'::text));


--
-- Name: appointments ex_appointments_client_slot; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.appointments
    ADD CONSTRAINT ex_appointments_client_slot EXCLUDE USING gist (client_id WITH =, tsrange(starts_at, ends_at, '[)'::text) WITH &&) WHERE (((status)::text <> 'Отменена'::text));


--
-- Name: roles roles_code_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.roles
    ADD CONSTRAINT roles_code_key UNIQUE (code);


--
-- Name: roles roles_name_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.roles
    ADD CONSTRAINT roles_name_key UNIQUE (name);


--
-- Name: roles roles_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.roles
    ADD CONSTRAINT roles_pkey PRIMARY KEY (id);


--
-- Name: services services_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.services
    ADD CONSTRAINT services_pkey PRIMARY KEY (id);


--
-- Name: users users_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_pkey PRIMARY KEY (id);


--
-- Name: barbers ux_barbers_name; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.barbers
    ADD CONSTRAINT ux_barbers_name UNIQUE (full_name);


--
-- Name: services ux_services_name; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.services
    ADD CONSTRAINT ux_services_name UNIQUE (name);


--
-- Name: users ux_users_login; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT ux_users_login UNIQUE (login);


--
-- Name: ix_appointments_barber; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ix_appointments_barber ON public.appointments USING btree (barber_id, starts_at);


--
-- Name: ix_appointments_client; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ix_appointments_client ON public.appointments USING btree (client_id, starts_at DESC);


--
-- Name: ix_appointments_starts_at; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ix_appointments_starts_at ON public.appointments USING btree (starts_at);


--
-- Name: ix_appointments_status; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ix_appointments_status ON public.appointments USING btree (status);


--
-- Name: ix_users_role; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ix_users_role ON public.users USING btree (role_id);


--
-- Name: ux_users_login_lower; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX ux_users_login_lower ON public.users USING btree (lower((login)::text));


--
-- Name: appointments trg_appointments_touch; Type: TRIGGER; Schema: public; Owner: -
--

CREATE TRIGGER trg_appointments_touch BEFORE UPDATE ON public.appointments FOR EACH ROW EXECUTE FUNCTION public.fn_touch_updated_at();


--
-- Name: appointments appointments_barber_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.appointments
    ADD CONSTRAINT appointments_barber_id_fkey FOREIGN KEY (barber_id) REFERENCES public.barbers(id) ON DELETE RESTRICT;


--
-- Name: appointments appointments_client_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.appointments
    ADD CONSTRAINT appointments_client_id_fkey FOREIGN KEY (client_id) REFERENCES public.users(id) ON DELETE RESTRICT;


--
-- Name: appointments appointments_created_by_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.appointments
    ADD CONSTRAINT appointments_created_by_fkey FOREIGN KEY (created_by) REFERENCES public.users(id) ON DELETE SET NULL;


--
-- Name: appointments appointments_service_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.appointments
    ADD CONSTRAINT appointments_service_id_fkey FOREIGN KEY (service_id) REFERENCES public.services(id) ON DELETE RESTRICT;


--
-- Name: users users_role_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_role_id_fkey FOREIGN KEY (role_id) REFERENCES public.roles(id) ON UPDATE CASCADE;


--
-- PostgreSQL database dump complete
--

\unrestrict GHtg8oyh1WNmFPnZfe6x3wBVaHR5rHn2GOrdQFxhb1uExaNGSBjOyKeIdHY7uIw

