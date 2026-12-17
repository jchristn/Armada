from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.usage_snapshot_status_enum import UsageSnapshotStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.usage_reservation_estimate import UsageReservationEstimate
    from ..models.usage_window import UsageWindow


T = TypeVar("T", bound="UsageSnapshotView")

_WIRE_NAMES = camel_names(
    "Runtime",
    "CaptainIds",
    "CapturedUtc",
    "Status",
    "Windows",
    "Stale",
    "RequestedIntervalSeconds",
    "EffectiveIntervalSeconds",
    "ReservationEstimates",
    "ReservationUncertain",
    "Id",
    "AccountId",
    "TenantId",
    "HostId",
    "HarborId",
    "Provider",
    "AccountKey",
    "LoginId",
    "CaptainNames",
    "ErrorCode",
    "ObservedUtc",
    "CapabilityReason",
)


@_attrs_define
class UsageSnapshotView:
    """
    Attributes:
        runtime (AgentRuntimeEnum):
        captain_ids (list[str]):
        captured_utc (datetime.datetime):
        status (UsageSnapshotStatusEnum):
        windows (list[UsageWindow]):
        stale (bool):
        requested_interval_seconds (int):
        effective_interval_seconds (int):
        reservation_estimates (list[UsageReservationEstimate]):
        reservation_uncertain (bool):
        id (None | str | Unset):
        account_id (None | str | Unset):
        tenant_id (None | str | Unset):
        host_id (None | str | Unset):
        harbor_id (None | str | Unset):
        provider (None | str | Unset):
        account_key (None | str | Unset):
        login_id (None | str | Unset):
        captain_names (list[None | str] | None | Unset):
        error_code (None | str | Unset):
        observed_utc (datetime.datetime | None | Unset):
        capability_reason (None | str | Unset):
    """

    runtime: AgentRuntimeEnum
    captain_ids: list[str]
    captured_utc: datetime.datetime
    status: UsageSnapshotStatusEnum
    windows: list[UsageWindow]
    stale: bool
    requested_interval_seconds: int
    effective_interval_seconds: int
    reservation_estimates: list[UsageReservationEstimate]
    reservation_uncertain: bool
    id: None | str | Unset = UNSET
    account_id: None | str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    host_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    provider: None | str | Unset = UNSET
    account_key: None | str | Unset = UNSET
    login_id: None | str | Unset = UNSET
    captain_names: list[None | str] | None | Unset = UNSET
    error_code: None | str | Unset = UNSET
    observed_utc: datetime.datetime | None | Unset = UNSET
    capability_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        runtime = self.runtime.value

        captain_ids = self.captain_ids

        captured_utc = utc_text(self.captured_utc)

        status = self.status.value

        windows = []
        for windows_item_data in self.windows:
            windows_item = windows_item_data.to_dict()
            windows.append(windows_item)

        stale = self.stale

        requested_interval_seconds = self.requested_interval_seconds

        effective_interval_seconds = self.effective_interval_seconds

        reservation_estimates = []
        for reservation_estimates_item_data in self.reservation_estimates:
            reservation_estimates_item = reservation_estimates_item_data.to_dict()
            reservation_estimates.append(reservation_estimates_item)

        reservation_uncertain = self.reservation_uncertain

        id: None | str | Unset
        if isinstance(self.id, Unset):
            id = UNSET
        else:
            id = self.id

        account_id: None | str | Unset
        if isinstance(self.account_id, Unset):
            account_id = UNSET
        else:
            account_id = self.account_id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        host_id: None | str | Unset
        if isinstance(self.host_id, Unset):
            host_id = UNSET
        else:
            host_id = self.host_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        provider: None | str | Unset
        if isinstance(self.provider, Unset):
            provider = UNSET
        else:
            provider = self.provider

        account_key: None | str | Unset
        if isinstance(self.account_key, Unset):
            account_key = UNSET
        else:
            account_key = self.account_key

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        captain_names: list[None | str] | None | Unset
        if isinstance(self.captain_names, Unset):
            captain_names = UNSET
        elif isinstance(self.captain_names, list):
            captain_names = []
            for captain_names_type_0_item_data in self.captain_names:
                captain_names_type_0_item: None | str
                captain_names_type_0_item = captain_names_type_0_item_data
                captain_names.append(captain_names_type_0_item)

        else:
            captain_names = self.captain_names

        error_code: None | str | Unset
        if isinstance(self.error_code, Unset):
            error_code = UNSET
        else:
            error_code = self.error_code

        observed_utc: None | str | Unset
        if isinstance(self.observed_utc, Unset):
            observed_utc = UNSET
        elif isinstance(self.observed_utc, datetime.datetime):
            observed_utc = utc_text(self.observed_utc)
        else:
            observed_utc = self.observed_utc

        capability_reason: None | str | Unset
        if isinstance(self.capability_reason, Unset):
            capability_reason = UNSET
        else:
            capability_reason = self.capability_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Runtime": runtime,
                "CaptainIds": captain_ids,
                "CapturedUtc": captured_utc,
                "Status": status,
                "Windows": windows,
                "Stale": stale,
                "RequestedIntervalSeconds": requested_interval_seconds,
                "EffectiveIntervalSeconds": effective_interval_seconds,
                "ReservationEstimates": reservation_estimates,
                "ReservationUncertain": reservation_uncertain,
            }
        )
        if id is not UNSET:
            field_dict["Id"] = id
        if account_id is not UNSET:
            field_dict["AccountId"] = account_id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if host_id is not UNSET:
            field_dict["HostId"] = host_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if account_key is not UNSET:
            field_dict["AccountKey"] = account_key
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if captain_names is not UNSET:
            field_dict["CaptainNames"] = captain_names
        if error_code is not UNSET:
            field_dict["ErrorCode"] = error_code
        if observed_utc is not UNSET:
            field_dict["ObservedUtc"] = observed_utc
        if capability_reason is not UNSET:
            field_dict["CapabilityReason"] = capability_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.usage_reservation_estimate import UsageReservationEstimate  # noqa: PLC0415
        from ..models.usage_window import UsageWindow  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        runtime = AgentRuntimeEnum(d.pop("Runtime"))

        captain_ids = cast(list[str], d.pop("CaptainIds"))

        captured_utc = datetime.datetime.fromisoformat(d.pop("CapturedUtc"))

        status = UsageSnapshotStatusEnum(d.pop("Status"))

        windows = []
        _windows = d.pop("Windows")
        for windows_item_data in _windows:
            windows_item = UsageWindow.from_dict(windows_item_data)

            windows.append(windows_item)

        stale = d.pop("Stale")

        requested_interval_seconds = d.pop("RequestedIntervalSeconds")

        effective_interval_seconds = d.pop("EffectiveIntervalSeconds")

        reservation_estimates = []
        _reservation_estimates = d.pop("ReservationEstimates")
        for reservation_estimates_item_data in _reservation_estimates:
            reservation_estimates_item = UsageReservationEstimate.from_dict(reservation_estimates_item_data)

            reservation_estimates.append(reservation_estimates_item)

        reservation_uncertain = d.pop("ReservationUncertain")

        def _parse_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        id = _parse_id(d.pop("Id", UNSET))

        def _parse_account_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_id = _parse_account_id(d.pop("AccountId", UNSET))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_host_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host_id = _parse_host_id(d.pop("HostId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider = _parse_provider(d.pop("Provider", UNSET))

        def _parse_account_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_key = _parse_account_key(d.pop("AccountKey", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_captain_names(data: object) -> list[None | str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                captain_names_type_0 = []
                _captain_names_type_0 = data
                for captain_names_type_0_item_data in _captain_names_type_0:

                    def _parse_captain_names_type_0_item(data: object) -> None | str:
                        if data is None:
                            return data
                        return cast(None | str, data)

                    captain_names_type_0_item = _parse_captain_names_type_0_item(captain_names_type_0_item_data)

                    captain_names_type_0.append(captain_names_type_0_item)

                return captain_names_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[None | str] | None | Unset, data)

        captain_names = _parse_captain_names(d.pop("CaptainNames", UNSET))

        def _parse_error_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_code = _parse_error_code(d.pop("ErrorCode", UNSET))

        def _parse_observed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                observed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return observed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        observed_utc = _parse_observed_utc(d.pop("ObservedUtc", UNSET))

        def _parse_capability_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        capability_reason = _parse_capability_reason(d.pop("CapabilityReason", UNSET))

        usage_snapshot_view = cls(
            runtime=runtime,
            captain_ids=captain_ids,
            captured_utc=captured_utc,
            status=status,
            windows=windows,
            stale=stale,
            requested_interval_seconds=requested_interval_seconds,
            effective_interval_seconds=effective_interval_seconds,
            reservation_estimates=reservation_estimates,
            reservation_uncertain=reservation_uncertain,
            id=id,
            account_id=account_id,
            tenant_id=tenant_id,
            host_id=host_id,
            harbor_id=harbor_id,
            provider=provider,
            account_key=account_key,
            login_id=login_id,
            captain_names=captain_names,
            error_code=error_code,
            observed_utc=observed_utc,
            capability_reason=capability_reason,
        )

        usage_snapshot_view.additional_properties = d
        return usage_snapshot_view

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
