from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runtime_login_attention_item import RuntimeLoginAttentionItem
    from ..models.runtime_login_closest_to_limit import RuntimeLoginClosestToLimit
    from ..models.runtime_login_host_count import RuntimeLoginHostCount
    from ..models.runtime_login_runtime_count import RuntimeLoginRuntimeCount
    from ..models.runtime_login_status_count import RuntimeLoginStatusCount


T = TypeVar("T", bound="RuntimeLoginOverview")

_WIRE_NAMES = camel_names(
    "Total",
    "Active",
    "SignedIn",
    "ByStatus",
    "ByRuntime",
    "ByHost",
    "AttentionCount",
    "Attention",
    "ExpiryWarningDays",
    "ComputedUtc",
    "TotalMs",
    "ClosestWeekly",
    "ClosestFiveHour",
)


@_attrs_define
class RuntimeLoginOverview:
    """
    Attributes:
        total (int):
        active (int):
        signed_in (int):
        by_status (list[RuntimeLoginStatusCount]):
        by_runtime (list[RuntimeLoginRuntimeCount]):
        by_host (list[RuntimeLoginHostCount]):
        attention_count (int):
        attention (list[RuntimeLoginAttentionItem]):
        expiry_warning_days (int):
        computed_utc (datetime.datetime):
        total_ms (float):
        closest_weekly (None | RuntimeLoginClosestToLimit | Unset):
        closest_five_hour (None | RuntimeLoginClosestToLimit | Unset):
    """

    total: int
    active: int
    signed_in: int
    by_status: list[RuntimeLoginStatusCount]
    by_runtime: list[RuntimeLoginRuntimeCount]
    by_host: list[RuntimeLoginHostCount]
    attention_count: int
    attention: list[RuntimeLoginAttentionItem]
    expiry_warning_days: int
    computed_utc: datetime.datetime
    total_ms: float
    closest_weekly: None | RuntimeLoginClosestToLimit | Unset = UNSET
    closest_five_hour: None | RuntimeLoginClosestToLimit | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.runtime_login_closest_to_limit import RuntimeLoginClosestToLimit  # noqa: PLC0415

        total = self.total

        active = self.active

        signed_in = self.signed_in

        by_status = []
        for by_status_item_data in self.by_status:
            by_status_item = by_status_item_data.to_dict()
            by_status.append(by_status_item)

        by_runtime = []
        for by_runtime_item_data in self.by_runtime:
            by_runtime_item = by_runtime_item_data.to_dict()
            by_runtime.append(by_runtime_item)

        by_host = []
        for by_host_item_data in self.by_host:
            by_host_item = by_host_item_data.to_dict()
            by_host.append(by_host_item)

        attention_count = self.attention_count

        attention = []
        for attention_item_data in self.attention:
            attention_item = attention_item_data.to_dict()
            attention.append(attention_item)

        expiry_warning_days = self.expiry_warning_days

        computed_utc = utc_text(self.computed_utc)

        total_ms = self.total_ms

        closest_weekly: dict[str, Any] | None | Unset
        if isinstance(self.closest_weekly, Unset):
            closest_weekly = UNSET
        elif isinstance(self.closest_weekly, RuntimeLoginClosestToLimit):
            closest_weekly = self.closest_weekly.to_dict()
        else:
            closest_weekly = self.closest_weekly

        closest_five_hour: dict[str, Any] | None | Unset
        if isinstance(self.closest_five_hour, Unset):
            closest_five_hour = UNSET
        elif isinstance(self.closest_five_hour, RuntimeLoginClosestToLimit):
            closest_five_hour = self.closest_five_hour.to_dict()
        else:
            closest_five_hour = self.closest_five_hour

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Total": total,
                "Active": active,
                "SignedIn": signed_in,
                "ByStatus": by_status,
                "ByRuntime": by_runtime,
                "ByHost": by_host,
                "AttentionCount": attention_count,
                "Attention": attention,
                "ExpiryWarningDays": expiry_warning_days,
                "ComputedUtc": computed_utc,
                "TotalMs": total_ms,
            }
        )
        if closest_weekly is not UNSET:
            field_dict["ClosestWeekly"] = closest_weekly
        if closest_five_hour is not UNSET:
            field_dict["ClosestFiveHour"] = closest_five_hour

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_attention_item import RuntimeLoginAttentionItem  # noqa: PLC0415
        from ..models.runtime_login_closest_to_limit import RuntimeLoginClosestToLimit  # noqa: PLC0415
        from ..models.runtime_login_host_count import RuntimeLoginHostCount  # noqa: PLC0415
        from ..models.runtime_login_runtime_count import RuntimeLoginRuntimeCount  # noqa: PLC0415
        from ..models.runtime_login_status_count import RuntimeLoginStatusCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        total = d.pop("Total")

        active = d.pop("Active")

        signed_in = d.pop("SignedIn")

        by_status = []
        _by_status = d.pop("ByStatus")
        for by_status_item_data in _by_status:
            by_status_item = RuntimeLoginStatusCount.from_dict(by_status_item_data)

            by_status.append(by_status_item)

        by_runtime = []
        _by_runtime = d.pop("ByRuntime")
        for by_runtime_item_data in _by_runtime:
            by_runtime_item = RuntimeLoginRuntimeCount.from_dict(by_runtime_item_data)

            by_runtime.append(by_runtime_item)

        by_host = []
        _by_host = d.pop("ByHost")
        for by_host_item_data in _by_host:
            by_host_item = RuntimeLoginHostCount.from_dict(by_host_item_data)

            by_host.append(by_host_item)

        attention_count = d.pop("AttentionCount")

        attention = []
        _attention = d.pop("Attention")
        for attention_item_data in _attention:
            attention_item = RuntimeLoginAttentionItem.from_dict(attention_item_data)

            attention.append(attention_item)

        expiry_warning_days = d.pop("ExpiryWarningDays")

        computed_utc = datetime.datetime.fromisoformat(d.pop("ComputedUtc"))

        total_ms = d.pop("TotalMs")

        def _parse_closest_weekly(data: object) -> None | RuntimeLoginClosestToLimit | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                closest_weekly_type_0 = RuntimeLoginClosestToLimit.from_dict(data)

                return closest_weekly_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeLoginClosestToLimit | Unset, data)

        closest_weekly = _parse_closest_weekly(d.pop("ClosestWeekly", UNSET))

        def _parse_closest_five_hour(data: object) -> None | RuntimeLoginClosestToLimit | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                closest_five_hour_type_0 = RuntimeLoginClosestToLimit.from_dict(data)

                return closest_five_hour_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeLoginClosestToLimit | Unset, data)

        closest_five_hour = _parse_closest_five_hour(d.pop("ClosestFiveHour", UNSET))

        runtime_login_overview = cls(
            total=total,
            active=active,
            signed_in=signed_in,
            by_status=by_status,
            by_runtime=by_runtime,
            by_host=by_host,
            attention_count=attention_count,
            attention=attention,
            expiry_warning_days=expiry_warning_days,
            computed_utc=computed_utc,
            total_ms=total_ms,
            closest_weekly=closest_weekly,
            closest_five_hour=closest_five_hour,
        )

        runtime_login_overview.additional_properties = d
        return runtime_login_overview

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
