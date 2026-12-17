from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="UsagePricingStatus")

_WIRE_NAMES = camel_names(
    "Enabled",
    "BaseUrl",
    "State",
    "RefreshIntervalMinutes",
    "ProviderCount",
    "ModelCount",
    "HistoryModelCount",
    "LastAttemptUtc",
    "LastSuccessUtc",
    "LastError",
    "AsOf",
)


@_attrs_define
class UsagePricingStatus:
    """
    Attributes:
        enabled (bool):
        base_url (str):
        state (str):
        refresh_interval_minutes (int):
        provider_count (int):
        model_count (int):
        history_model_count (int):
        last_attempt_utc (datetime.datetime | None | Unset):
        last_success_utc (datetime.datetime | None | Unset):
        last_error (None | str | Unset):
        as_of (None | str | Unset):
    """

    enabled: bool
    base_url: str
    state: str
    refresh_interval_minutes: int
    provider_count: int
    model_count: int
    history_model_count: int
    last_attempt_utc: datetime.datetime | None | Unset = UNSET
    last_success_utc: datetime.datetime | None | Unset = UNSET
    last_error: None | str | Unset = UNSET
    as_of: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        base_url = self.base_url

        state = self.state

        refresh_interval_minutes = self.refresh_interval_minutes

        provider_count = self.provider_count

        model_count = self.model_count

        history_model_count = self.history_model_count

        last_attempt_utc: None | str | Unset
        if isinstance(self.last_attempt_utc, Unset):
            last_attempt_utc = UNSET
        elif isinstance(self.last_attempt_utc, datetime.datetime):
            last_attempt_utc = utc_text(self.last_attempt_utc)
        else:
            last_attempt_utc = self.last_attempt_utc

        last_success_utc: None | str | Unset
        if isinstance(self.last_success_utc, Unset):
            last_success_utc = UNSET
        elif isinstance(self.last_success_utc, datetime.datetime):
            last_success_utc = utc_text(self.last_success_utc)
        else:
            last_success_utc = self.last_success_utc

        last_error: None | str | Unset
        if isinstance(self.last_error, Unset):
            last_error = UNSET
        else:
            last_error = self.last_error

        as_of: None | str | Unset
        if isinstance(self.as_of, Unset):
            as_of = UNSET
        else:
            as_of = self.as_of

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Enabled": enabled,
                "BaseUrl": base_url,
                "State": state,
                "RefreshIntervalMinutes": refresh_interval_minutes,
                "ProviderCount": provider_count,
                "ModelCount": model_count,
                "HistoryModelCount": history_model_count,
            }
        )
        if last_attempt_utc is not UNSET:
            field_dict["LastAttemptUtc"] = last_attempt_utc
        if last_success_utc is not UNSET:
            field_dict["LastSuccessUtc"] = last_success_utc
        if last_error is not UNSET:
            field_dict["LastError"] = last_error
        if as_of is not UNSET:
            field_dict["AsOf"] = as_of

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled")

        base_url = d.pop("BaseUrl")

        state = d.pop("State")

        refresh_interval_minutes = d.pop("RefreshIntervalMinutes")

        provider_count = d.pop("ProviderCount")

        model_count = d.pop("ModelCount")

        history_model_count = d.pop("HistoryModelCount")

        def _parse_last_attempt_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_attempt_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_attempt_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_attempt_utc = _parse_last_attempt_utc(d.pop("LastAttemptUtc", UNSET))

        def _parse_last_success_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_success_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_success_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_success_utc = _parse_last_success_utc(d.pop("LastSuccessUtc", UNSET))

        def _parse_last_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error = _parse_last_error(d.pop("LastError", UNSET))

        def _parse_as_of(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        as_of = _parse_as_of(d.pop("AsOf", UNSET))

        usage_pricing_status = cls(
            enabled=enabled,
            base_url=base_url,
            state=state,
            refresh_interval_minutes=refresh_interval_minutes,
            provider_count=provider_count,
            model_count=model_count,
            history_model_count=history_model_count,
            last_attempt_utc=last_attempt_utc,
            last_success_utc=last_success_utc,
            last_error=last_error,
            as_of=as_of,
        )

        usage_pricing_status.additional_properties = d
        return usage_pricing_status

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
