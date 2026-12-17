from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.usage_window_reset_kind_enum import UsageWindowResetKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="UsageWindow")

_WIRE_NAMES = camel_names(
    "name",
    "usedPercent",
    "used",
    "limit",
    "unit",
    "windowMinutes",
    "resetsUtc",
    "model",
    "scope",
    "resetKind",
    "configurationRevision",
    "coverageNote",
)


@_attrs_define
class UsageWindow:
    """
    Attributes:
        name (str):
        used_percent (float | None | Unset):
        used (int | None | Unset):
        limit (int | None | Unset):
        unit (None | str | Unset):
        window_minutes (int | None | Unset):
        resets_utc (datetime.datetime | None | Unset):
        model (None | str | Unset):
        scope (None | str | Unset):
        reset_kind (None | Unset | UsageWindowResetKindEnum):
        configuration_revision (None | str | Unset):
        coverage_note (None | str | Unset):
    """

    name: str
    used_percent: float | None | Unset = UNSET
    used: int | None | Unset = UNSET
    limit: int | None | Unset = UNSET
    unit: None | str | Unset = UNSET
    window_minutes: int | None | Unset = UNSET
    resets_utc: datetime.datetime | None | Unset = UNSET
    model: None | str | Unset = UNSET
    scope: None | str | Unset = UNSET
    reset_kind: None | Unset | UsageWindowResetKindEnum = UNSET
    configuration_revision: None | str | Unset = UNSET
    coverage_note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        used_percent: float | None | Unset
        if isinstance(self.used_percent, Unset):
            used_percent = UNSET
        else:
            used_percent = self.used_percent

        used: int | None | Unset
        if isinstance(self.used, Unset):
            used = UNSET
        else:
            used = self.used

        limit: int | None | Unset
        if isinstance(self.limit, Unset):
            limit = UNSET
        else:
            limit = self.limit

        unit: None | str | Unset
        if isinstance(self.unit, Unset):
            unit = UNSET
        else:
            unit = self.unit

        window_minutes: int | None | Unset
        if isinstance(self.window_minutes, Unset):
            window_minutes = UNSET
        else:
            window_minutes = self.window_minutes

        resets_utc: None | str | Unset
        if isinstance(self.resets_utc, Unset):
            resets_utc = UNSET
        elif isinstance(self.resets_utc, datetime.datetime):
            resets_utc = utc_text(self.resets_utc)
        else:
            resets_utc = self.resets_utc

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        scope: None | str | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        else:
            scope = self.scope

        reset_kind: None | str | Unset
        if isinstance(self.reset_kind, Unset):
            reset_kind = UNSET
        elif isinstance(self.reset_kind, UsageWindowResetKindEnum):
            reset_kind = self.reset_kind.value
        else:
            reset_kind = self.reset_kind

        configuration_revision: None | str | Unset
        if isinstance(self.configuration_revision, Unset):
            configuration_revision = UNSET
        else:
            configuration_revision = self.configuration_revision

        coverage_note: None | str | Unset
        if isinstance(self.coverage_note, Unset):
            coverage_note = UNSET
        else:
            coverage_note = self.coverage_note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "name": name,
            }
        )
        if used_percent is not UNSET:
            field_dict["usedPercent"] = used_percent
        if used is not UNSET:
            field_dict["used"] = used
        if limit is not UNSET:
            field_dict["limit"] = limit
        if unit is not UNSET:
            field_dict["unit"] = unit
        if window_minutes is not UNSET:
            field_dict["windowMinutes"] = window_minutes
        if resets_utc is not UNSET:
            field_dict["resetsUtc"] = resets_utc
        if model is not UNSET:
            field_dict["model"] = model
        if scope is not UNSET:
            field_dict["scope"] = scope
        if reset_kind is not UNSET:
            field_dict["resetKind"] = reset_kind
        if configuration_revision is not UNSET:
            field_dict["configurationRevision"] = configuration_revision
        if coverage_note is not UNSET:
            field_dict["coverageNote"] = coverage_note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("name")

        def _parse_used_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        used_percent = _parse_used_percent(d.pop("usedPercent", UNSET))

        def _parse_used(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        used = _parse_used(d.pop("used", UNSET))

        def _parse_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        limit = _parse_limit(d.pop("limit", UNSET))

        def _parse_unit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        unit = _parse_unit(d.pop("unit", UNSET))

        def _parse_window_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        window_minutes = _parse_window_minutes(d.pop("windowMinutes", UNSET))

        def _parse_resets_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                resets_utc_type_0 = datetime.datetime.fromisoformat(data)

                return resets_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        resets_utc = _parse_resets_utc(d.pop("resetsUtc", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("model", UNSET))

        def _parse_scope(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope = _parse_scope(d.pop("scope", UNSET))

        def _parse_reset_kind(data: object) -> None | Unset | UsageWindowResetKindEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                reset_kind_type_0 = UsageWindowResetKindEnum(data)

                return reset_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageWindowResetKindEnum, data)

        reset_kind = _parse_reset_kind(d.pop("resetKind", UNSET))

        def _parse_configuration_revision(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        configuration_revision = _parse_configuration_revision(d.pop("configurationRevision", UNSET))

        def _parse_coverage_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        coverage_note = _parse_coverage_note(d.pop("coverageNote", UNSET))

        usage_window = cls(
            name=name,
            used_percent=used_percent,
            used=used,
            limit=limit,
            unit=unit,
            window_minutes=window_minutes,
            resets_utc=resets_utc,
            model=model,
            scope=scope,
            reset_kind=reset_kind,
            configuration_revision=configuration_revision,
            coverage_note=coverage_note,
        )

        usage_window.additional_properties = d
        return usage_window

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
