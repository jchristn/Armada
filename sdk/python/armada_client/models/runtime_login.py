from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.host_platform_enum import HostPlatformEnum
from ..models.runtime_login_mode_enum import RuntimeLoginModeEnum
from ..models.runtime_login_renewal_outcome_enum import RuntimeLoginRenewalOutcomeEnum
from ..models.runtime_login_status_enum import RuntimeLoginStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runtime_login_usage_summary import RuntimeLoginUsageSummary


T = TypeVar("T", bound="RuntimeLogin")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Runtime",
    "HostPlatform",
    "Mode",
    "HasApiKey",
    "Status",
    "RenewalFailureStreak",
    "Active",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "HarborId",
    "HostName",
    "ConfigDirectory",
    "ApiKeyPreview",
    "ApiKeyUpdatedUtc",
    "apiKey",
    "AccountEmail",
    "AccountOrganization",
    "AccountPlan",
    "StatusDetail",
    "LoginExpiresUtc",
    "LastVerifiedUtc",
    "LastRenewedUtc",
    "LastRenewalAttemptUtc",
    "LastRenewalOutcome",
    "MaxConcurrentMissions",
    "Notes",
    "Usage",
)


@_attrs_define
class RuntimeLogin:
    """
    Attributes:
        id (str):
        name (str):
        runtime (AgentRuntimeEnum):
        host_platform (HostPlatformEnum):
        mode (RuntimeLoginModeEnum):
        has_api_key (bool):
        status (RuntimeLoginStatusEnum):
        renewal_failure_streak (int):
        active (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        harbor_id (None | str | Unset):
        host_name (None | str | Unset):
        config_directory (None | str | Unset):
        api_key_preview (None | str | Unset):
        api_key_updated_utc (datetime.datetime | None | Unset):
        api_key (None | str | Unset):
        account_email (None | str | Unset):
        account_organization (None | str | Unset):
        account_plan (None | str | Unset):
        status_detail (None | str | Unset):
        login_expires_utc (datetime.datetime | None | Unset):
        last_verified_utc (datetime.datetime | None | Unset):
        last_renewed_utc (datetime.datetime | None | Unset):
        last_renewal_attempt_utc (datetime.datetime | None | Unset):
        last_renewal_outcome (None | RuntimeLoginRenewalOutcomeEnum | Unset):
        max_concurrent_missions (int | None | Unset):
        notes (None | str | Unset):
        usage (None | RuntimeLoginUsageSummary | Unset):
    """

    id: str
    name: str
    runtime: AgentRuntimeEnum
    host_platform: HostPlatformEnum
    mode: RuntimeLoginModeEnum
    has_api_key: bool
    status: RuntimeLoginStatusEnum
    renewal_failure_streak: int
    active: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    host_name: None | str | Unset = UNSET
    config_directory: None | str | Unset = UNSET
    api_key_preview: None | str | Unset = UNSET
    api_key_updated_utc: datetime.datetime | None | Unset = UNSET
    api_key: None | str | Unset = UNSET
    account_email: None | str | Unset = UNSET
    account_organization: None | str | Unset = UNSET
    account_plan: None | str | Unset = UNSET
    status_detail: None | str | Unset = UNSET
    login_expires_utc: datetime.datetime | None | Unset = UNSET
    last_verified_utc: datetime.datetime | None | Unset = UNSET
    last_renewed_utc: datetime.datetime | None | Unset = UNSET
    last_renewal_attempt_utc: datetime.datetime | None | Unset = UNSET
    last_renewal_outcome: None | RuntimeLoginRenewalOutcomeEnum | Unset = UNSET
    max_concurrent_missions: int | None | Unset = UNSET
    notes: None | str | Unset = UNSET
    usage: None | RuntimeLoginUsageSummary | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.runtime_login_usage_summary import RuntimeLoginUsageSummary  # noqa: PLC0415

        id = self.id

        name = self.name

        runtime = self.runtime.value

        host_platform = self.host_platform.value

        mode = self.mode.value

        has_api_key = self.has_api_key

        status = self.status.value

        renewal_failure_streak = self.renewal_failure_streak

        active = self.active

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        host_name: None | str | Unset
        if isinstance(self.host_name, Unset):
            host_name = UNSET
        else:
            host_name = self.host_name

        config_directory: None | str | Unset
        if isinstance(self.config_directory, Unset):
            config_directory = UNSET
        else:
            config_directory = self.config_directory

        api_key_preview: None | str | Unset
        if isinstance(self.api_key_preview, Unset):
            api_key_preview = UNSET
        else:
            api_key_preview = self.api_key_preview

        api_key_updated_utc: None | str | Unset
        if isinstance(self.api_key_updated_utc, Unset):
            api_key_updated_utc = UNSET
        elif isinstance(self.api_key_updated_utc, datetime.datetime):
            api_key_updated_utc = utc_text(self.api_key_updated_utc)
        else:
            api_key_updated_utc = self.api_key_updated_utc

        api_key: None | str | Unset
        if isinstance(self.api_key, Unset):
            api_key = UNSET
        else:
            api_key = self.api_key

        account_email: None | str | Unset
        if isinstance(self.account_email, Unset):
            account_email = UNSET
        else:
            account_email = self.account_email

        account_organization: None | str | Unset
        if isinstance(self.account_organization, Unset):
            account_organization = UNSET
        else:
            account_organization = self.account_organization

        account_plan: None | str | Unset
        if isinstance(self.account_plan, Unset):
            account_plan = UNSET
        else:
            account_plan = self.account_plan

        status_detail: None | str | Unset
        if isinstance(self.status_detail, Unset):
            status_detail = UNSET
        else:
            status_detail = self.status_detail

        login_expires_utc: None | str | Unset
        if isinstance(self.login_expires_utc, Unset):
            login_expires_utc = UNSET
        elif isinstance(self.login_expires_utc, datetime.datetime):
            login_expires_utc = utc_text(self.login_expires_utc)
        else:
            login_expires_utc = self.login_expires_utc

        last_verified_utc: None | str | Unset
        if isinstance(self.last_verified_utc, Unset):
            last_verified_utc = UNSET
        elif isinstance(self.last_verified_utc, datetime.datetime):
            last_verified_utc = utc_text(self.last_verified_utc)
        else:
            last_verified_utc = self.last_verified_utc

        last_renewed_utc: None | str | Unset
        if isinstance(self.last_renewed_utc, Unset):
            last_renewed_utc = UNSET
        elif isinstance(self.last_renewed_utc, datetime.datetime):
            last_renewed_utc = utc_text(self.last_renewed_utc)
        else:
            last_renewed_utc = self.last_renewed_utc

        last_renewal_attempt_utc: None | str | Unset
        if isinstance(self.last_renewal_attempt_utc, Unset):
            last_renewal_attempt_utc = UNSET
        elif isinstance(self.last_renewal_attempt_utc, datetime.datetime):
            last_renewal_attempt_utc = utc_text(self.last_renewal_attempt_utc)
        else:
            last_renewal_attempt_utc = self.last_renewal_attempt_utc

        last_renewal_outcome: None | str | Unset
        if isinstance(self.last_renewal_outcome, Unset):
            last_renewal_outcome = UNSET
        elif isinstance(self.last_renewal_outcome, RuntimeLoginRenewalOutcomeEnum):
            last_renewal_outcome = self.last_renewal_outcome.value
        else:
            last_renewal_outcome = self.last_renewal_outcome

        max_concurrent_missions: int | None | Unset
        if isinstance(self.max_concurrent_missions, Unset):
            max_concurrent_missions = UNSET
        else:
            max_concurrent_missions = self.max_concurrent_missions

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

        usage: dict[str, Any] | None | Unset
        if isinstance(self.usage, Unset):
            usage = UNSET
        elif isinstance(self.usage, RuntimeLoginUsageSummary):
            usage = self.usage.to_dict()
        else:
            usage = self.usage

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Runtime": runtime,
                "HostPlatform": host_platform,
                "Mode": mode,
                "HasApiKey": has_api_key,
                "Status": status,
                "RenewalFailureStreak": renewal_failure_streak,
                "Active": active,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if host_name is not UNSET:
            field_dict["HostName"] = host_name
        if config_directory is not UNSET:
            field_dict["ConfigDirectory"] = config_directory
        if api_key_preview is not UNSET:
            field_dict["ApiKeyPreview"] = api_key_preview
        if api_key_updated_utc is not UNSET:
            field_dict["ApiKeyUpdatedUtc"] = api_key_updated_utc
        if api_key is not UNSET:
            field_dict["apiKey"] = api_key
        if account_email is not UNSET:
            field_dict["AccountEmail"] = account_email
        if account_organization is not UNSET:
            field_dict["AccountOrganization"] = account_organization
        if account_plan is not UNSET:
            field_dict["AccountPlan"] = account_plan
        if status_detail is not UNSET:
            field_dict["StatusDetail"] = status_detail
        if login_expires_utc is not UNSET:
            field_dict["LoginExpiresUtc"] = login_expires_utc
        if last_verified_utc is not UNSET:
            field_dict["LastVerifiedUtc"] = last_verified_utc
        if last_renewed_utc is not UNSET:
            field_dict["LastRenewedUtc"] = last_renewed_utc
        if last_renewal_attempt_utc is not UNSET:
            field_dict["LastRenewalAttemptUtc"] = last_renewal_attempt_utc
        if last_renewal_outcome is not UNSET:
            field_dict["LastRenewalOutcome"] = last_renewal_outcome
        if max_concurrent_missions is not UNSET:
            field_dict["MaxConcurrentMissions"] = max_concurrent_missions
        if notes is not UNSET:
            field_dict["Notes"] = notes
        if usage is not UNSET:
            field_dict["Usage"] = usage

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_usage_summary import RuntimeLoginUsageSummary  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        runtime = AgentRuntimeEnum(d.pop("Runtime"))

        host_platform = HostPlatformEnum(d.pop("HostPlatform"))

        mode = RuntimeLoginModeEnum(d.pop("Mode"))

        has_api_key = d.pop("HasApiKey")

        status = RuntimeLoginStatusEnum(d.pop("Status"))

        renewal_failure_streak = d.pop("RenewalFailureStreak")

        active = d.pop("Active")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_host_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host_name = _parse_host_name(d.pop("HostName", UNSET))

        def _parse_config_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        config_directory = _parse_config_directory(d.pop("ConfigDirectory", UNSET))

        def _parse_api_key_preview(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        api_key_preview = _parse_api_key_preview(d.pop("ApiKeyPreview", UNSET))

        def _parse_api_key_updated_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                api_key_updated_utc_type_0 = datetime.datetime.fromisoformat(data)

                return api_key_updated_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        api_key_updated_utc = _parse_api_key_updated_utc(d.pop("ApiKeyUpdatedUtc", UNSET))

        def _parse_api_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        api_key = _parse_api_key(d.pop("apiKey", UNSET))

        def _parse_account_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_email = _parse_account_email(d.pop("AccountEmail", UNSET))

        def _parse_account_organization(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_organization = _parse_account_organization(d.pop("AccountOrganization", UNSET))

        def _parse_account_plan(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_plan = _parse_account_plan(d.pop("AccountPlan", UNSET))

        def _parse_status_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status_detail = _parse_status_detail(d.pop("StatusDetail", UNSET))

        def _parse_login_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                login_expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return login_expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        login_expires_utc = _parse_login_expires_utc(d.pop("LoginExpiresUtc", UNSET))

        def _parse_last_verified_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_verified_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_verified_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_verified_utc = _parse_last_verified_utc(d.pop("LastVerifiedUtc", UNSET))

        def _parse_last_renewed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_renewed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_renewed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_renewed_utc = _parse_last_renewed_utc(d.pop("LastRenewedUtc", UNSET))

        def _parse_last_renewal_attempt_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_renewal_attempt_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_renewal_attempt_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_renewal_attempt_utc = _parse_last_renewal_attempt_utc(d.pop("LastRenewalAttemptUtc", UNSET))

        def _parse_last_renewal_outcome(data: object) -> None | RuntimeLoginRenewalOutcomeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_renewal_outcome_type_0 = RuntimeLoginRenewalOutcomeEnum(data)

                return last_renewal_outcome_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeLoginRenewalOutcomeEnum | Unset, data)

        last_renewal_outcome = _parse_last_renewal_outcome(d.pop("LastRenewalOutcome", UNSET))

        def _parse_max_concurrent_missions(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_concurrent_missions = _parse_max_concurrent_missions(d.pop("MaxConcurrentMissions", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("Notes", UNSET))

        def _parse_usage(data: object) -> None | RuntimeLoginUsageSummary | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                usage_type_0 = RuntimeLoginUsageSummary.from_dict(data)

                return usage_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeLoginUsageSummary | Unset, data)

        usage = _parse_usage(d.pop("Usage", UNSET))

        runtime_login = cls(
            id=id,
            name=name,
            runtime=runtime,
            host_platform=host_platform,
            mode=mode,
            has_api_key=has_api_key,
            status=status,
            renewal_failure_streak=renewal_failure_streak,
            active=active,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            harbor_id=harbor_id,
            host_name=host_name,
            config_directory=config_directory,
            api_key_preview=api_key_preview,
            api_key_updated_utc=api_key_updated_utc,
            api_key=api_key,
            account_email=account_email,
            account_organization=account_organization,
            account_plan=account_plan,
            status_detail=status_detail,
            login_expires_utc=login_expires_utc,
            last_verified_utc=last_verified_utc,
            last_renewed_utc=last_renewed_utc,
            last_renewal_attempt_utc=last_renewal_attempt_utc,
            last_renewal_outcome=last_renewal_outcome,
            max_concurrent_missions=max_concurrent_missions,
            notes=notes,
            usage=usage,
        )

        runtime_login.additional_properties = d
        return runtime_login

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
