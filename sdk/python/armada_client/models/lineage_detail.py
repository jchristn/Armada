from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.freeze_hold import FreezeHold
    from ..models.guard_event import GuardEvent
    from ..models.lineage import Lineage
    from ..models.lineage_mission import LineageMission
    from ..models.lineage_totals import LineageTotals


T = TypeVar("T", bound="LineageDetail")

_WIRE_NAMES = camel_names(
    "Lineage",
    "RootTotals",
    "Missions",
    "Caused",
    "GuardEvents",
    "Hold",
)


@_attrs_define
class LineageDetail:
    """
    Attributes:
        lineage (Lineage):
        root_totals (LineageTotals):
        missions (list[LineageMission]):
        caused (list[Lineage]):
        guard_events (list[GuardEvent]):
        hold (FreezeHold | None | Unset):
    """

    lineage: Lineage
    root_totals: LineageTotals
    missions: list[LineageMission]
    caused: list[Lineage]
    guard_events: list[GuardEvent]
    hold: FreezeHold | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.freeze_hold import FreezeHold  # noqa: PLC0415

        lineage = self.lineage.to_dict()

        root_totals = self.root_totals.to_dict()

        missions = []
        for missions_item_data in self.missions:
            missions_item = missions_item_data.to_dict()
            missions.append(missions_item)

        caused = []
        for caused_item_data in self.caused:
            caused_item = caused_item_data.to_dict()
            caused.append(caused_item)

        guard_events = []
        for guard_events_item_data in self.guard_events:
            guard_events_item = guard_events_item_data.to_dict()
            guard_events.append(guard_events_item)

        hold: dict[str, Any] | None | Unset
        if isinstance(self.hold, Unset):
            hold = UNSET
        elif isinstance(self.hold, FreezeHold):
            hold = self.hold.to_dict()
        else:
            hold = self.hold

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Lineage": lineage,
                "RootTotals": root_totals,
                "Missions": missions,
                "Caused": caused,
                "GuardEvents": guard_events,
            }
        )
        if hold is not UNSET:
            field_dict["Hold"] = hold

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.freeze_hold import FreezeHold  # noqa: PLC0415
        from ..models.guard_event import GuardEvent  # noqa: PLC0415
        from ..models.lineage import Lineage  # noqa: PLC0415
        from ..models.lineage_mission import LineageMission  # noqa: PLC0415
        from ..models.lineage_totals import LineageTotals  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        lineage = Lineage.from_dict(d.pop("Lineage"))

        root_totals = LineageTotals.from_dict(d.pop("RootTotals"))

        missions = []
        _missions = d.pop("Missions")
        for missions_item_data in _missions:
            missions_item = LineageMission.from_dict(missions_item_data)

            missions.append(missions_item)

        caused = []
        _caused = d.pop("Caused")
        for caused_item_data in _caused:
            caused_item = Lineage.from_dict(caused_item_data)

            caused.append(caused_item)

        guard_events = []
        _guard_events = d.pop("GuardEvents")
        for guard_events_item_data in _guard_events:
            guard_events_item = GuardEvent.from_dict(guard_events_item_data)

            guard_events.append(guard_events_item)

        def _parse_hold(data: object) -> FreezeHold | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                hold_type_0 = FreezeHold.from_dict(data)

                return hold_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FreezeHold | None | Unset, data)

        hold = _parse_hold(d.pop("Hold", UNSET))

        lineage_detail = cls(
            lineage=lineage,
            root_totals=root_totals,
            missions=missions,
            caused=caused,
            guard_events=guard_events,
            hold=hold,
        )

        lineage_detail.additional_properties = d
        return lineage_detail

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
