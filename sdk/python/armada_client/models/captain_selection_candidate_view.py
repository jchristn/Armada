from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.usage_selection_band_enum import UsageSelectionBandEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="CaptainSelectionCandidateView")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "CaptainAvailable",
    "CaptainName",
    "Band",
    "ReasonCode",
    "CanSelect",
    "Rank",
    "ActualSelection",
    "HypotheticalSelection",
    "Model",
    "AvailablePercent",
    "NextReconsiderUtc",
    "CapturedUtc",
    "LoginId",
    "LossReasonCode",
    "ActiveMissionCount",
    "MaxConcurrency",
    "StageP50Ms",
)


@_attrs_define
class CaptainSelectionCandidateView:
    """
    Attributes:
        captain_id (str):
        captain_available (bool):
        captain_name (str):
        band (UsageSelectionBandEnum):
        reason_code (str):
        can_select (bool):
        rank (int):
        actual_selection (bool):
        hypothetical_selection (bool):
        model (None | str | Unset):
        available_percent (float | None | Unset):
        next_reconsider_utc (datetime.datetime | None | Unset):
        captured_utc (datetime.datetime | None | Unset):
        login_id (None | str | Unset):
        loss_reason_code (None | str | Unset):
        active_mission_count (int | None | Unset):
        max_concurrency (int | None | Unset):
        stage_p50_ms (int | None | Unset):
    """

    captain_id: str
    captain_available: bool
    captain_name: str
    band: UsageSelectionBandEnum
    reason_code: str
    can_select: bool
    rank: int
    actual_selection: bool
    hypothetical_selection: bool
    model: None | str | Unset = UNSET
    available_percent: float | None | Unset = UNSET
    next_reconsider_utc: datetime.datetime | None | Unset = UNSET
    captured_utc: datetime.datetime | None | Unset = UNSET
    login_id: None | str | Unset = UNSET
    loss_reason_code: None | str | Unset = UNSET
    active_mission_count: int | None | Unset = UNSET
    max_concurrency: int | None | Unset = UNSET
    stage_p50_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        captain_available = self.captain_available

        captain_name = self.captain_name

        band = self.band.value

        reason_code = self.reason_code

        can_select = self.can_select

        rank = self.rank

        actual_selection = self.actual_selection

        hypothetical_selection = self.hypothetical_selection

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        available_percent: float | None | Unset
        if isinstance(self.available_percent, Unset):
            available_percent = UNSET
        else:
            available_percent = self.available_percent

        next_reconsider_utc: None | str | Unset
        if isinstance(self.next_reconsider_utc, Unset):
            next_reconsider_utc = UNSET
        elif isinstance(self.next_reconsider_utc, datetime.datetime):
            next_reconsider_utc = utc_text(self.next_reconsider_utc)
        else:
            next_reconsider_utc = self.next_reconsider_utc

        captured_utc: None | str | Unset
        if isinstance(self.captured_utc, Unset):
            captured_utc = UNSET
        elif isinstance(self.captured_utc, datetime.datetime):
            captured_utc = utc_text(self.captured_utc)
        else:
            captured_utc = self.captured_utc

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        loss_reason_code: None | str | Unset
        if isinstance(self.loss_reason_code, Unset):
            loss_reason_code = UNSET
        else:
            loss_reason_code = self.loss_reason_code

        active_mission_count: int | None | Unset
        if isinstance(self.active_mission_count, Unset):
            active_mission_count = UNSET
        else:
            active_mission_count = self.active_mission_count

        max_concurrency: int | None | Unset
        if isinstance(self.max_concurrency, Unset):
            max_concurrency = UNSET
        else:
            max_concurrency = self.max_concurrency

        stage_p50_ms: int | None | Unset
        if isinstance(self.stage_p50_ms, Unset):
            stage_p50_ms = UNSET
        else:
            stage_p50_ms = self.stage_p50_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CaptainId": captain_id,
                "CaptainAvailable": captain_available,
                "CaptainName": captain_name,
                "Band": band,
                "ReasonCode": reason_code,
                "CanSelect": can_select,
                "Rank": rank,
                "ActualSelection": actual_selection,
                "HypotheticalSelection": hypothetical_selection,
            }
        )
        if model is not UNSET:
            field_dict["Model"] = model
        if available_percent is not UNSET:
            field_dict["AvailablePercent"] = available_percent
        if next_reconsider_utc is not UNSET:
            field_dict["NextReconsiderUtc"] = next_reconsider_utc
        if captured_utc is not UNSET:
            field_dict["CapturedUtc"] = captured_utc
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if loss_reason_code is not UNSET:
            field_dict["LossReasonCode"] = loss_reason_code
        if active_mission_count is not UNSET:
            field_dict["ActiveMissionCount"] = active_mission_count
        if max_concurrency is not UNSET:
            field_dict["MaxConcurrency"] = max_concurrency
        if stage_p50_ms is not UNSET:
            field_dict["StageP50Ms"] = stage_p50_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId")

        captain_available = d.pop("CaptainAvailable")

        captain_name = d.pop("CaptainName")

        band = UsageSelectionBandEnum(d.pop("Band"))

        reason_code = d.pop("ReasonCode")

        can_select = d.pop("CanSelect")

        rank = d.pop("Rank")

        actual_selection = d.pop("ActualSelection")

        hypothetical_selection = d.pop("HypotheticalSelection")

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_available_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        available_percent = _parse_available_percent(d.pop("AvailablePercent", UNSET))

        def _parse_next_reconsider_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                next_reconsider_utc_type_0 = datetime.datetime.fromisoformat(data)

                return next_reconsider_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        next_reconsider_utc = _parse_next_reconsider_utc(d.pop("NextReconsiderUtc", UNSET))

        def _parse_captured_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                captured_utc_type_0 = datetime.datetime.fromisoformat(data)

                return captured_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        captured_utc = _parse_captured_utc(d.pop("CapturedUtc", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_loss_reason_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        loss_reason_code = _parse_loss_reason_code(d.pop("LossReasonCode", UNSET))

        def _parse_active_mission_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        active_mission_count = _parse_active_mission_count(d.pop("ActiveMissionCount", UNSET))

        def _parse_max_concurrency(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_concurrency = _parse_max_concurrency(d.pop("MaxConcurrency", UNSET))

        def _parse_stage_p50_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stage_p50_ms = _parse_stage_p50_ms(d.pop("StageP50Ms", UNSET))

        captain_selection_candidate_view = cls(
            captain_id=captain_id,
            captain_available=captain_available,
            captain_name=captain_name,
            band=band,
            reason_code=reason_code,
            can_select=can_select,
            rank=rank,
            actual_selection=actual_selection,
            hypothetical_selection=hypothetical_selection,
            model=model,
            available_percent=available_percent,
            next_reconsider_utc=next_reconsider_utc,
            captured_utc=captured_utc,
            login_id=login_id,
            loss_reason_code=loss_reason_code,
            active_mission_count=active_mission_count,
            max_concurrency=max_concurrency,
            stage_p50_ms=stage_p50_ms,
        )

        captain_selection_candidate_view.additional_properties = d
        return captain_selection_candidate_view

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
