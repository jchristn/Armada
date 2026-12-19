from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_status_enum import MissionStatusEnum
from ..models.voyage_blocker_reason_enum import VoyageBlockerReasonEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.voyage_blocker_action import VoyageBlockerAction
    from ..models.voyage_blocker_summary_params_type_0 import VoyageBlockerSummaryParamsType0


T = TypeVar("T", bound="VoyageBlocker")

_WIRE_NAMES = camel_names(
    "Reason",
    "SinceUtc",
    "Summary",
    "Actions",
    "MissionId",
    "MissionTitle",
    "EmployeeName",
    "MissionStatus",
    "DetailCode",
    "CaptainId",
    "EstimatedClearUtc",
    "SummaryKey",
    "SummaryParams",
)


@_attrs_define
class VoyageBlocker:
    """
    Attributes:
        reason (VoyageBlockerReasonEnum):
        since_utc (datetime.datetime):
        summary (str):
        actions (list[VoyageBlockerAction]):
        mission_id (None | str | Unset):
        mission_title (None | str | Unset):
        employee_name (None | str | Unset):
        mission_status (MissionStatusEnum | None | Unset):
        detail_code (None | str | Unset):
        captain_id (None | str | Unset):
        estimated_clear_utc (datetime.datetime | None | Unset):
        summary_key (None | str | Unset):
        summary_params (None | Unset | VoyageBlockerSummaryParamsType0):
    """

    reason: VoyageBlockerReasonEnum
    since_utc: datetime.datetime
    summary: str
    actions: list[VoyageBlockerAction]
    mission_id: None | str | Unset = UNSET
    mission_title: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    mission_status: MissionStatusEnum | None | Unset = UNSET
    detail_code: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    estimated_clear_utc: datetime.datetime | None | Unset = UNSET
    summary_key: None | str | Unset = UNSET
    summary_params: None | Unset | VoyageBlockerSummaryParamsType0 = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.voyage_blocker_summary_params_type_0 import VoyageBlockerSummaryParamsType0  # noqa: PLC0415

        reason = self.reason.value

        since_utc = utc_text(self.since_utc)

        summary = self.summary

        actions = []
        for actions_item_data in self.actions:
            actions_item = actions_item_data.to_dict()
            actions.append(actions_item)

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        mission_title: None | str | Unset
        if isinstance(self.mission_title, Unset):
            mission_title = UNSET
        else:
            mission_title = self.mission_title

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        mission_status: None | str | Unset
        if isinstance(self.mission_status, Unset):
            mission_status = UNSET
        elif isinstance(self.mission_status, MissionStatusEnum):
            mission_status = self.mission_status.value
        else:
            mission_status = self.mission_status

        detail_code: None | str | Unset
        if isinstance(self.detail_code, Unset):
            detail_code = UNSET
        else:
            detail_code = self.detail_code

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        estimated_clear_utc: None | str | Unset
        if isinstance(self.estimated_clear_utc, Unset):
            estimated_clear_utc = UNSET
        elif isinstance(self.estimated_clear_utc, datetime.datetime):
            estimated_clear_utc = utc_text(self.estimated_clear_utc)
        else:
            estimated_clear_utc = self.estimated_clear_utc

        summary_key: None | str | Unset
        if isinstance(self.summary_key, Unset):
            summary_key = UNSET
        else:
            summary_key = self.summary_key

        summary_params: dict[str, Any] | None | Unset
        if isinstance(self.summary_params, Unset):
            summary_params = UNSET
        elif isinstance(self.summary_params, VoyageBlockerSummaryParamsType0):
            summary_params = self.summary_params.to_dict()
        else:
            summary_params = self.summary_params

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Reason": reason,
                "SinceUtc": since_utc,
                "Summary": summary,
                "Actions": actions,
            }
        )
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if mission_title is not UNSET:
            field_dict["MissionTitle"] = mission_title
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if mission_status is not UNSET:
            field_dict["MissionStatus"] = mission_status
        if detail_code is not UNSET:
            field_dict["DetailCode"] = detail_code
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if estimated_clear_utc is not UNSET:
            field_dict["EstimatedClearUtc"] = estimated_clear_utc
        if summary_key is not UNSET:
            field_dict["SummaryKey"] = summary_key
        if summary_params is not UNSET:
            field_dict["SummaryParams"] = summary_params

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.voyage_blocker_action import VoyageBlockerAction  # noqa: PLC0415
        from ..models.voyage_blocker_summary_params_type_0 import VoyageBlockerSummaryParamsType0  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        reason = VoyageBlockerReasonEnum(d.pop("Reason"))

        since_utc = datetime.datetime.fromisoformat(d.pop("SinceUtc"))

        summary = d.pop("Summary")

        actions = []
        _actions = d.pop("Actions")
        for actions_item_data in _actions:
            actions_item = VoyageBlockerAction.from_dict(actions_item_data)

            actions.append(actions_item)

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_mission_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_title = _parse_mission_title(d.pop("MissionTitle", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_mission_status(data: object) -> MissionStatusEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                mission_status_type_0 = MissionStatusEnum(data)

                return mission_status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionStatusEnum | None | Unset, data)

        mission_status = _parse_mission_status(d.pop("MissionStatus", UNSET))

        def _parse_detail_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail_code = _parse_detail_code(d.pop("DetailCode", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_estimated_clear_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                estimated_clear_utc_type_0 = datetime.datetime.fromisoformat(data)

                return estimated_clear_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        estimated_clear_utc = _parse_estimated_clear_utc(d.pop("EstimatedClearUtc", UNSET))

        def _parse_summary_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary_key = _parse_summary_key(d.pop("SummaryKey", UNSET))

        def _parse_summary_params(data: object) -> None | Unset | VoyageBlockerSummaryParamsType0:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                summary_params_type_0 = VoyageBlockerSummaryParamsType0.from_dict(data)

                return summary_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VoyageBlockerSummaryParamsType0, data)

        summary_params = _parse_summary_params(d.pop("SummaryParams", UNSET))

        voyage_blocker = cls(
            reason=reason,
            since_utc=since_utc,
            summary=summary,
            actions=actions,
            mission_id=mission_id,
            mission_title=mission_title,
            employee_name=employee_name,
            mission_status=mission_status,
            detail_code=detail_code,
            captain_id=captain_id,
            estimated_clear_utc=estimated_clear_utc,
            summary_key=summary_key,
            summary_params=summary_params,
        )

        voyage_blocker.additional_properties = d
        return voyage_blocker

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
